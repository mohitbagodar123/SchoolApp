using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts;
using School.Tenancy.Domain.Entities;

namespace School.Tenancy.Infrastructure.Services;

public sealed class SchoolSignatureService : ISchoolSignatureService
{
    public const long MaxSignatureSizeBytes = 2 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg" };

    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;
    private readonly string _uploadsRoot;

    public SchoolSignatureService(
        ITenancyDbContext db,
        ISystemScope systemScope,
        IConfiguration configuration)
    {
        _db = db;
        _systemScope = systemScope;
        _uploadsRoot = configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
    }

    public async Task<SchoolSignaturesDto> GetSignaturesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get school signatures");
        var settings = await _db.SchoolSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        return MapDto(tenantId, settings);
    }

    public async Task<SchoolSignatureBytes> GetSignatureBytesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get school signature bytes for PDF");
        var settings = await _db.SchoolSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings is null)
        {
            return new SchoolSignatureBytes(null, null, null, null, null, null, null);
        }

        var principalBytes = await ReadFileIfExistsAsync(tenantId, settings.PrincipalSignaturePath, cancellationToken);
        var sealBytes = await ReadFileIfExistsAsync(tenantId, settings.SchoolSealPath, cancellationToken);
        var examCtrlBytes = await ReadFileIfExistsAsync(tenantId, settings.ExamControllerSignaturePath, cancellationToken);
        var authSigBytes = await ReadFileIfExistsAsync(tenantId, settings.AuthorizedSignatoryPath, cancellationToken);

        // AuthorizedSignatory falls back to Principal when unset
        var effectiveAuthBytes = authSigBytes ?? principalBytes;
        var effectiveAuthName = !string.IsNullOrWhiteSpace(settings.AuthorizedSignatoryName)
            ? settings.AuthorizedSignatoryName
            : settings.PrincipalSignatoryName;

        return new SchoolSignatureBytes(
            principalBytes,
            settings.PrincipalSignatoryName,
            sealBytes,
            examCtrlBytes,
            settings.ExamControllerName,
            effectiveAuthBytes,
            effectiveAuthName);
    }

    public async Task<SchoolSignaturesDto> SaveSignatureAsync(
        Guid tenantId,
        string role,
        Stream fileStream,
        string fileName,
        string? signatoryName,
        CancellationToken cancellationToken = default)
    {
        var normalizedRole = NormalizeRole(role);
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            throw new ArgumentException("Only PNG or JPG image files are allowed for signatures.", nameof(fileName));
        }

        using var ms = new MemoryStream();
        await fileStream.CopyToAsync(ms, cancellationToken);
        if (ms.Length == 0 || ms.Length > MaxSignatureSizeBytes)
        {
            throw new ArgumentException("Signature image must be between 1 byte and 2 MB.", nameof(fileStream));
        }

        var bytes = ms.ToArray();
        if (!HasValidImageSignature(ext, bytes))
        {
            throw new ArgumentException("Uploaded file content does not match its declared PNG/JPG extension.", nameof(fileName));
        }

        var folder = Path.Combine(_uploadsRoot, "signatures", tenantId.ToString("N"));
        Directory.CreateDirectory(folder);
        var storedFileName = $"{normalizedRole}_{Guid.CreateVersion7():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(folder, storedFileName);
        await File.WriteAllBytesAsync(fullPath, bytes, cancellationToken);

        var settings = await _db.SchoolSettings
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings is null)
        {
            settings = new SchoolSettings { TenantId = tenantId };
            _db.SchoolSettings.Add(settings);
        }

        var trimmedName = string.IsNullOrWhiteSpace(signatoryName) ? null : signatoryName.Trim();
        string? oldPath = null;

        switch (normalizedRole)
        {
            case "principal":
                oldPath = settings.PrincipalSignaturePath;
                settings.PrincipalSignaturePath = storedFileName;
                if (trimmedName is not null) settings.PrincipalSignatoryName = trimmedName;
                break;
            case "seal":
                oldPath = settings.SchoolSealPath;
                settings.SchoolSealPath = storedFileName;
                break;
            case "exam-controller":
                oldPath = settings.ExamControllerSignaturePath;
                settings.ExamControllerSignaturePath = storedFileName;
                if (trimmedName is not null) settings.ExamControllerName = trimmedName;
                break;
            case "authorized-signatory":
                oldPath = settings.AuthorizedSignatoryPath;
                settings.AuthorizedSignatoryPath = storedFileName;
                if (trimmedName is not null) settings.AuthorizedSignatoryName = trimmedName;
                break;
        }

        settings.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        DeleteOldFileSafe(tenantId, oldPath);
        return MapDto(tenantId, settings);
    }

    public async Task<byte[]?> GetRoleImageBytesAsync(Guid tenantId, string role, CancellationToken cancellationToken = default)
    {
        var normalizedRole = NormalizeRole(role);
        using var scope = _systemScope.Begin("Get role signature image");
        var settings = await _db.SchoolSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings is null) return null;

        var path = normalizedRole switch
        {
            "principal" => settings.PrincipalSignaturePath,
            "seal" => settings.SchoolSealPath,
            "exam-controller" => settings.ExamControllerSignaturePath,
            "authorized-signatory" => settings.AuthorizedSignatoryPath,
            _ => null
        };

        return await ReadFileIfExistsAsync(tenantId, path, cancellationToken);
    }

    public async Task<SchoolSignaturesDto> DeleteSignatureAsync(Guid tenantId, string role, CancellationToken cancellationToken = default)
    {
        var normalizedRole = NormalizeRole(role);
        var settings = await _db.SchoolSettings
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings is null)
        {
            return MapDto(tenantId, null);
        }

        string? oldPath = null;
        switch (normalizedRole)
        {
            case "principal":
                oldPath = settings.PrincipalSignaturePath;
                settings.PrincipalSignaturePath = null;
                settings.PrincipalSignatoryName = null;
                break;
            case "seal":
                oldPath = settings.SchoolSealPath;
                settings.SchoolSealPath = null;
                break;
            case "exam-controller":
                oldPath = settings.ExamControllerSignaturePath;
                settings.ExamControllerSignaturePath = null;
                settings.ExamControllerName = null;
                break;
            case "authorized-signatory":
                oldPath = settings.AuthorizedSignatoryPath;
                settings.AuthorizedSignatoryPath = null;
                settings.AuthorizedSignatoryName = null;
                break;
        }

        settings.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        DeleteOldFileSafe(tenantId, oldPath);
        return MapDto(tenantId, settings);
    }

    private static string NormalizeRole(string role)
    {
        var normalized = role.Trim().ToLowerInvariant();
        return normalized switch
        {
            "principal" or "seal" or "exam-controller" or "authorized-signatory" => normalized,
            _ => throw new ArgumentException($"Unsupported signature role '{role}'.", nameof(role))
        };
    }

    private static bool HasValidImageSignature(string ext, ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 4) return false;
        return ext.ToLowerInvariant() switch
        {
            ".png" => bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
            ".jpg" or ".jpeg" => bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            _ => false
        };
    }

    private async Task<byte[]?> ReadFileIfExistsAsync(Guid tenantId, string? storedFileName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(storedFileName)) return null;
        var safeName = Path.GetFileName(storedFileName);
        var baseFolder = Path.GetFullPath(Path.Combine(_uploadsRoot, "signatures", tenantId.ToString("N")));
        if (!baseFolder.EndsWith(Path.DirectorySeparatorChar)) baseFolder += Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(Path.Combine(baseFolder, safeName));
        if (!fullPath.StartsWith(baseFolder, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
        {
            return null;
        }
        return await File.ReadAllBytesAsync(fullPath, ct);
    }

    private void DeleteOldFileSafe(Guid tenantId, string? storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName)) return;
        var safeName = Path.GetFileName(storedFileName);
        var baseFolder = Path.GetFullPath(Path.Combine(_uploadsRoot, "signatures", tenantId.ToString("N")));
        var fullPath = Path.GetFullPath(Path.Combine(baseFolder, safeName));
        if (fullPath.StartsWith(baseFolder, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static SchoolSignaturesDto MapDto(Guid tenantId, SchoolSettings? s) => new(
        tenantId,
        new SchoolSignatureSlotDto(
            "principal",
            !string.IsNullOrWhiteSpace(s?.PrincipalSignaturePath),
            s?.PrincipalSignatoryName,
            !string.IsNullOrWhiteSpace(s?.PrincipalSignaturePath) ? "/api/v1/schools/current/signatures/principal/image" : null),
        new SchoolSignatureSlotDto(
            "seal",
            !string.IsNullOrWhiteSpace(s?.SchoolSealPath),
            null,
            !string.IsNullOrWhiteSpace(s?.SchoolSealPath) ? "/api/v1/schools/current/signatures/seal/image" : null),
        new SchoolSignatureSlotDto(
            "exam-controller",
            !string.IsNullOrWhiteSpace(s?.ExamControllerSignaturePath),
            s?.ExamControllerName,
            !string.IsNullOrWhiteSpace(s?.ExamControllerSignaturePath) ? "/api/v1/schools/current/signatures/exam-controller/image" : null),
        new SchoolSignatureSlotDto(
            "authorized-signatory",
            !string.IsNullOrWhiteSpace(s?.AuthorizedSignatoryPath),
            s?.AuthorizedSignatoryName,
            !string.IsNullOrWhiteSpace(s?.AuthorizedSignatoryPath) ? "/api/v1/schools/current/signatures/authorized-signatory/image" : null));
}
