using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using School.Identity.Contracts;
using School.Records.Application.Common;
using School.Records.Contracts;
using School.SharedKernel.MultiTenancy;

namespace School.Records.Infrastructure.Services;

public sealed class StaffSignatureService : IStaffSignatureService
{
    public const long MaxSignatureSizeBytes = 2 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg" };

    private readonly IRecordsDbContext _db;
    private readonly ISystemScope _systemScope;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly string _uploadsRoot;

    public StaffSignatureService(
        IRecordsDbContext db,
        ISystemScope systemScope,
        ICurrentUser currentUser,
        IConfiguration configuration,
        IUserDirectory? userDirectory = null)
    {
        _db = db;
        _systemScope = systemScope;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _uploadsRoot = configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
    }

    public async Task<StaffSignatureBytes?> GetClassTeacherSignatureAsync(
        Guid tenantId,
        Guid sectionId,
        CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get class teacher signature for PDF");
        var assignment = await _db.TeachingAssignments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(t => t.Staff)
            .FirstOrDefaultAsync(t =>
                t.TenantId == tenantId &&
                t.SectionId == sectionId &&
                t.IsClassTeacher &&
                t.Staff != null &&
                t.Staff.DeletedAt == null,
                cancellationToken);

        if (assignment?.Staff is null || string.IsNullOrWhiteSpace(assignment.Staff.SignaturePath))
        {
            return null;
        }

        var bytes = await ReadFileIfExistsAsync(tenantId, assignment.Staff.SignaturePath, cancellationToken);
        if (bytes is null || bytes.Length == 0)
        {
            return null;
        }

        return new StaffSignatureBytes(assignment.Staff.Id, assignment.Staff.FullName, bytes);
    }

    public async Task<byte[]?> GetStaffSignatureBytesAsync(
        Guid tenantId,
        Guid staffId,
        CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get staff signature bytes");
        var staff = await _db.Staff
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == staffId && s.DeletedAt == null, cancellationToken);

        if (staff is null || string.IsNullOrWhiteSpace(staff.SignaturePath))
        {
            return null;
        }

        return await ReadFileIfExistsAsync(tenantId, staff.SignaturePath, cancellationToken);
    }

    public async Task<string> SaveStaffSignatureAsync(
        Guid tenantId,
        Guid staffId,
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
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

        var staff = await _db.Staff
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == staffId && s.DeletedAt == null, cancellationToken)
            ?? throw new KeyNotFoundException($"Staff member '{staffId}' not found.");

        var folder = Path.Combine(_uploadsRoot, "signatures", tenantId.ToString("N"), "staff");
        Directory.CreateDirectory(folder);
        var storedFileName = $"{staffId:N}_{Guid.CreateVersion7():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(folder, storedFileName);
        await File.WriteAllBytesAsync(fullPath, bytes, cancellationToken);

        var oldPath = staff.SignaturePath;
        staff.SignaturePath = storedFileName;
        staff.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        DeleteOldFileSafe(tenantId, oldPath);
        return $"/api/v1/staff/{staffId}/signature/image";
    }

    public async Task DeleteStaffSignatureAsync(
        Guid tenantId,
        Guid staffId,
        CancellationToken cancellationToken = default)
    {
        var staff = await _db.Staff
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == staffId && s.DeletedAt == null, cancellationToken);

        if (staff is null || string.IsNullOrWhiteSpace(staff.SignaturePath))
        {
            return;
        }

        var oldPath = staff.SignaturePath;
        staff.SignaturePath = null;
        staff.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        DeleteOldFileSafe(tenantId, oldPath);
    }

    public async Task<Guid?> ResolveCurrentStaffIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value == Guid.Empty || _userDirectory is null)
        {
            return null;
        }

        var mobile = await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken);
        if (string.IsNullOrWhiteSpace(mobile))
        {
            return null;
        }

        var normalized = mobile.Trim();
        var staff = await _db.Staff
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.TenantId == tenantId &&
                s.DeletedAt == null &&
                s.Mobile == normalized,
                cancellationToken);

        return staff?.Id;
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

    private async Task<byte[]?> ReadFileIfExistsAsync(Guid tenantId, string storedFileName, CancellationToken ct)
    {
        var safeName = Path.GetFileName(storedFileName);
        var baseFolder = Path.GetFullPath(Path.Combine(_uploadsRoot, "signatures", tenantId.ToString("N"), "staff"));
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
        var baseFolder = Path.GetFullPath(Path.Combine(_uploadsRoot, "signatures", tenantId.ToString("N"), "staff"));
        var fullPath = Path.GetFullPath(Path.Combine(baseFolder, safeName));
        if (fullPath.StartsWith(baseFolder, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
