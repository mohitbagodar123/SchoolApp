using System.Globalization;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;
using School.Tenancy.Domain.Entities;
using School.Tenancy.Domain.Events;

namespace School.Tenancy.Application.Commands.Imports;

public record UploadImportFileCommand(
    string Type,
    string FileName,
    Stream FileStream,
    bool IsDryRun = true,
    Guid? TargetSchoolId = null) : ICommand<ImportJobDto>;

public class UploadImportFileCommandValidator : AbstractValidator<UploadImportFileCommand>
{
    public UploadImportFileCommandValidator()
    {
        RuleFor(x => x.Type).NotEmpty().Must(t => t is "Students" or "Staff" or "Guardians")
            .WithMessage("Import type must be 'Students', 'Staff', or 'Guardians'.");
        RuleFor(x => x.FileName).NotEmpty();
        RuleFor(x => x.FileStream).NotNull();
    }
}

public class UploadImportFileCommandHandler : ICommandHandler<UploadImportFileCommand, ImportJobDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICsvImportParser _csvParser;
    private readonly ILogger<UploadImportFileCommandHandler> _logger;
    private readonly IRecordsImportService? _recordsImportService;
    private readonly ISystemScope? _systemScope;
    private readonly IUserProvisioningService? _userProvisioningService;

    public UploadImportFileCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ICsvImportParser csvParser,
        ILogger<UploadImportFileCommandHandler> logger,
        IRecordsImportService? recordsImportService = null,
        ISystemScope? systemScope = null,
        IUserProvisioningService? userProvisioningService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _csvParser = csvParser;
        _logger = logger;
        _recordsImportService = recordsImportService;
        _systemScope = systemScope;
        _userProvisioningService = userProvisioningService;
    }

    public async Task<Result<ImportJobDto>> HandleAsync(UploadImportFileCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var scope = command.TargetSchoolId.HasValue
            ? _systemScope?.Begin("Platform SuperAdmin CSV import upload")
            : null;

        var tenantId = command.TargetSchoolId ?? _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ImportJobDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;

        var importJob = new ImportJob
        {
            TenantId = currentTenantId,
            Type = command.Type,
            FileName = command.FileName,
            IsDryRun = command.IsDryRun,
            Status = "Validating"
        };

        _db.ImportJobs.Add(importJob);
        await _db.SaveChangesAsync(cancellationToken);

        // Parse and validate stream
        var parseResult = await _csvParser.ParseAndValidateAsync(
            command.FileStream,
            command.Type,
            currentTenantId,
            importJob.Id,
            cancellationToken);

        // Save errors if any
        if (parseResult.Errors.Count > 0)
        {
            _db.ImportRowErrors.AddRange(parseResult.Errors);
        }

        var errorRows = parseResult.Errors.Select(e => e.RowNumber).Distinct().Count();
        var successRows = parseResult.TotalRows - errorRows;

        if (errorRows == 0 && parseResult.ValidRecords.Count > 0)
        {
            importJob.ParsedRowsJson = JsonSerializer.Serialize(parseResult.ValidRecords.Select(r => r.Data));
        }

        List<ProvisionedCredentialDto>? provisionedCredentials = null;
        if (command.IsDryRun)
        {
            importJob.MarkDryRunCompleted(parseResult.TotalRows, successRows, errorRows);
        }
        else
        {
            importJob.MarkImportCompleted(parseResult.TotalRows, successRows, errorRows);
            if (errorRows == 0 && _recordsImportService is not null && !string.IsNullOrWhiteSpace(importJob.ParsedRowsJson))
            {
                var applyResult = await ImportApplyHelper.ApplyAsync(
                    _db,
                    _recordsImportService,
                    _userProvisioningService,
                    currentTenantId,
                    importJob,
                    cancellationToken);
                provisionedCredentials = applyResult.ProvisionedCredentials;
                importJob.ParsedRowsJson = null; // Scrub bulk PII once committed
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Import job {JobId} ({Type}) finished. DryRun: {IsDryRun}, Total: {Total}, Errors: {Errors}",
            importJob.Id, importJob.Type, command.IsDryRun, parseResult.TotalRows, errorRows);

        var errorDtos = parseResult.Errors.Select(e => new ImportRowErrorDto(
            e.Id,
            e.RowNumber,
            e.ColumnName,
            e.ErrorCode,
            e.ErrorMessage,
            e.RawValue)).ToList();

        return Result<ImportJobDto>.Success(new ImportJobDto(
            importJob.Id,
            importJob.Type,
            importJob.Status,
            importJob.FileName,
            importJob.TotalRows,
            importJob.ProcessedRows,
            importJob.SuccessRows,
            importJob.ErrorRows,
            importJob.IsDryRun,
            importJob.CreatedAt,
            importJob.CompletedAt,
            errorDtos,
            provisionedCredentials));
    }
}

public record CommitImportCommand(Guid ImportJobId, Guid? TargetSchoolId = null) : ICommand<CommitImportResultDto>;

public class CommitImportCommandHandler : ICommandHandler<CommitImportCommand, CommitImportResultDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IOutboxWriter _outbox;
    private readonly ILogger<CommitImportCommandHandler> _logger;
    private readonly IRecordsImportService? _recordsImportService;
    private readonly ISystemScope? _systemScope;
    private readonly IUserProvisioningService? _userProvisioningService;

    public CommitImportCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        IOutboxWriter outbox,
        ILogger<CommitImportCommandHandler> logger,
        IRecordsImportService? recordsImportService = null,
        ISystemScope? systemScope = null,
        IUserProvisioningService? userProvisioningService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _outbox = outbox;
        _logger = logger;
        _recordsImportService = recordsImportService;
        _systemScope = systemScope;
        _userProvisioningService = userProvisioningService;
    }

    public async Task<Result<CommitImportResultDto>> HandleAsync(CommitImportCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var scope = command.TargetSchoolId.HasValue
            ? _systemScope?.Begin("Platform SuperAdmin CSV import commit")
            : null;

        var tenantId = command.TargetSchoolId ?? _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<CommitImportResultDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var job = await _db.ImportJobs
            .FirstOrDefaultAsync(j => j.Id == command.ImportJobId && j.TenantId == currentTenantId, cancellationToken);

        if (job is null)
        {
            return Result<CommitImportResultDto>.Failure(Error.NotFound("IMPORT_NOT_FOUND", "Import job not found."));
        }

        // Per TEN-006: commit is allowed only after a dry-run with zero blocking errors
        if (job.Status == "DryRunFailed" || job.ErrorRows > 0)
        {
            return Result<CommitImportResultDto>.Failure(Error.Conflict("IMPORT_HAS_ERRORS",
                $"Cannot commit import with {job.ErrorRows} unresolved errors. Please fix errors and re-upload."));
        }

        if (job.Status != "DryRunCompleted")
        {
            return Result<CommitImportResultDto>.Failure(Error.Conflict("INVALID_STATUS",
                $"Import job is in status '{job.Status}'. Only 'DryRunCompleted' jobs can be committed."));
        }

        var createdCount = 0;
        var updatedCount = 0;
        var provisionedCredentials = new List<ProvisionedCredentialDto>();
        if (_recordsImportService is not null && !string.IsNullOrWhiteSpace(job.ParsedRowsJson))
        {
            var applyResult = await ImportApplyHelper.ApplyAsync(
                _db,
                _recordsImportService,
                _userProvisioningService,
                currentTenantId,
                job,
                cancellationToken);
            createdCount = applyResult.CreatedCount;
            updatedCount = applyResult.UpdatedCount;
            provisionedCredentials = applyResult.ProvisionedCredentials;
            job.ParsedRowsJson = null; // Scrub bulk PII once committed
        }

        job.Status = "Completed";
        job.CompletedAt = DateTimeOffset.UtcNow;
        job.UpdatedAt = DateTimeOffset.UtcNow;

        // Fire outbox domain event for downstream consumers
        await _outbox.EnqueueAsync(
            new ImportJobCommittedDomainEvent(currentTenantId, job.Id, job.Type, job.TotalRows),
            tenantId: currentTenantId,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Import job {JobId} ({Type}) committed successfully with {Count} rows ({Provisioned} new credentials)",
            job.Id, job.Type, job.TotalRows, provisionedCredentials.Count);

        return Result<CommitImportResultDto>.Success(new CommitImportResultDto(
            job.Id,
            createdCount,
            updatedCount,
            provisionedCredentials));
    }
}

internal static class ImportApplyHelper
{
    public static async Task<(int CreatedCount, int UpdatedCount, List<ProvisionedCredentialDto> ProvisionedCredentials)> ApplyAsync(
        ITenancyDbContext db,
        IRecordsImportService recordsImportService,
        IUserProvisioningService? userProvisioningService,
        Guid tenantId,
        ImportJob job,
        CancellationToken cancellationToken)
    {
        var provisioned = new List<ProvisionedCredentialDto>();
        if (string.IsNullOrWhiteSpace(job.ParsedRowsJson))
        {
            return (0, 0, provisioned);
        }

        var rawRows = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(job.ParsedRowsJson);
        if (rawRows is null || rawRows.Count == 0)
        {
            return (0, 0, provisioned);
        }

        var rows = rawRows.Select(r => new Dictionary<string, string>(r, StringComparer.OrdinalIgnoreCase)).ToList();

        ImportApplyResultDto? applyResult = null;
        if (string.Equals(job.Type, "Students", StringComparison.OrdinalIgnoreCase))
        {
            var classes = await db.ClassRooms
                .Include(c => c.Sections)
                .Where(c => c.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            var studentDtos = new List<StudentImportRowDto>(rows.Count);
            foreach (var row in rows)
            {
                var className = CleanText(Get(row, "Class"));
                var sectionName = CleanText(Get(row, "Section"));
                var (classRoomId, sectionId) = await EnsureClassAndSectionAsync(db, classes, tenantId, className, sectionName, cancellationToken);

                studentDtos.Add(new StudentImportRowDto(
                    AdmissionNumber: CleanText(Get(row, "AdmissionNumber")),
                    FirstName: CleanText(Get(row, "FirstName")),
                    LastName: CleanText(Get(row, "LastName")),
                    DateOfBirth: ParseDate(CleanStructured(Get(row, "DateOfBirth"))),
                    Gender: CleanStructured(Get(row, "Gender")),
                    ClassRoomId: classRoomId,
                    SectionId: sectionId,
                    RollNumber: NullIfEmpty(CleanStructured(Get(row, "RollNumber"))),
                    Address: NullIfEmpty(CleanText(Get(row, "Address"))),
                    GuardianMobile: NullIfEmpty(CleanStructured(Get(row, "GuardianMobile"))),
                    GuardianName: NullIfEmpty(CleanText(Get(row, "GuardianName"))),
                    GuardianRelationship: NullIfEmpty(CleanText(Get(row, "GuardianRelationship")))));
            }

            applyResult = await recordsImportService.ImportStudentsAsync(tenantId, studentDtos, cancellationToken);
        }
        else if (string.Equals(job.Type, "Staff", StringComparison.OrdinalIgnoreCase))
        {
            var staffDtos = rows.Select(row => new StaffImportRowDto(
                EmployeeCode: CleanText(Get(row, "EmployeeCode")),
                FirstName: CleanText(Get(row, "FirstName")),
                LastName: CleanText(Get(row, "LastName")),
                Email: CleanStructured(Get(row, "Email")),
                Mobile: CleanStructured(Get(row, "Mobile")),
                Role: CleanStructured(Get(row, "Role")),
                Designation: NullIfEmpty(CleanText(Get(row, "Designation"))))).ToList();

            applyResult = await recordsImportService.ImportStaffAsync(tenantId, staffDtos, cancellationToken);
        }
        else if (string.Equals(job.Type, "Guardians", StringComparison.OrdinalIgnoreCase))
        {
            var guardianDtos = rows.Select(row => new GuardianImportRowDto(
                Mobile: CleanStructured(Get(row, "Mobile")),
                FirstName: CleanText(Get(row, "FirstName")),
                LastName: CleanText(Get(row, "LastName")),
                Email: NullIfEmpty(CleanStructured(Get(row, "Email"))),
                Address: NullIfEmpty(CleanText(Get(row, "Address"))))).ToList();

            applyResult = await recordsImportService.ImportGuardiansAsync(tenantId, guardianDtos, cancellationToken);
        }

        if (userProvisioningService is not null && applyResult is not null)
        {
            if (applyResult.Staff is { Count: > 0 })
            {
                var staffRequests = applyResult.Staff.Select(staff => new ProvisionStaffAccountRequest(
                    TenantId: tenantId,
                    StaffId: staff.StaffId,
                    Email: staff.Email,
                    Mobile: staff.Mobile,
                    Role: staff.Role,
                    OverwriteExistingPassword: false)).ToList();

                var staffResults = await userProvisioningService.ProvisionOrResetStaffBatchAsync(staffRequests, cancellationToken);
                for (var i = 0; i < applyResult.Staff.Count && i < staffResults.Count; i++)
                {
                    var res = staffResults[i];
                    if (res.IsSuccess && !string.IsNullOrWhiteSpace(res.Value.TemporaryPassword))
                    {
                        var staff = applyResult.Staff[i];
                        provisioned.Add(new ProvisionedCredentialDto(
                            staff.Role,
                            staff.FullName,
                            res.Value.Email,
                            res.Value.TemporaryPassword,
                            res.Value.MustChangePassword));
                    }
                }
            }

            if (applyResult.Guardians is { Count: > 0 })
            {
                var guardianRequests = applyResult.Guardians.Select(guardian => new ProvisionParentAccountRequest(
                    TenantId: tenantId,
                    GuardianId: guardian.GuardianId,
                    Mobile: guardian.Mobile,
                    Email: guardian.Email,
                    OverwriteExistingPin: false)).ToList();

                var guardianResults = await userProvisioningService.ProvisionOrResetParentsBatchAsync(guardianRequests, cancellationToken);
                for (var i = 0; i < applyResult.Guardians.Count && i < guardianResults.Count; i++)
                {
                    var res = guardianResults[i];
                    if (res.IsSuccess && !string.IsNullOrWhiteSpace(res.Value.TemporaryPin))
                    {
                        var guardian = applyResult.Guardians[i];
                        provisioned.Add(new ProvisionedCredentialDto(
                            "Parent",
                            guardian.FullName,
                            res.Value.Mobile,
                            res.Value.TemporaryPin,
                            res.Value.MustChangePassword));
                    }
                }
            }
        }

        return (applyResult?.CreatedCount ?? 0, applyResult?.UpdatedCount ?? 0, provisioned);
    }

    private static async Task<(Guid ClassRoomId, Guid SectionId)> EnsureClassAndSectionAsync(
        ITenancyDbContext db,
        List<ClassRoom> classes,
        Guid tenantId,
        string className,
        string sectionName,
        CancellationToken cancellationToken)
    {
        var existingClass = classes.FirstOrDefault(c => string.Equals(c.Name, className, StringComparison.OrdinalIgnoreCase));
        if (existingClass is null)
        {
            existingClass = new ClassRoom
            {
                TenantId = tenantId,
                Name = className,
                DisplayOrder = classes.Count + 1
            };
            db.ClassRooms.Add(existingClass);
            classes.Add(existingClass);
            await db.SaveChangesAsync(cancellationToken);
        }

        var existingSection = existingClass.Sections.FirstOrDefault(s => string.Equals(s.Name, sectionName, StringComparison.OrdinalIgnoreCase));
        if (existingSection is null)
        {
            existingSection = new Section
            {
                TenantId = tenantId,
                ClassRoomId = existingClass.Id,
                Name = sectionName,
                Capacity = 40
            };
            db.Sections.Add(existingSection);
            existingClass.Sections.Add(existingSection);
            await db.SaveChangesAsync(cancellationToken);
        }

        return (existingClass.Id, existingSection.Id);
    }

    private static string Get(Dictionary<string, string> row, string key) =>
        row.TryGetValue(key, out var val) ? val : string.Empty;

    // Preserve formula neutralization prefix on free-text fields so downstream CSV exports stay safe
    private static string CleanText(string val) =>
        CsvSanitizer.Neutralize(val).Trim();

    private static string CleanStructured(string val) =>
        CsvSanitizer.StripLeadingApostrophe(val).Trim();

    private static string? NullIfEmpty(string val) =>
        string.IsNullOrWhiteSpace(val) ? null : val;

    private static DateOnly ParseDate(string val)
    {
        string[] formats = ["yyyy-MM-dd", "dd-MM-yyyy", "yyyy/MM/dd", "dd/MM/yyyy"];
        return DateOnly.TryParseExact(val, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : new DateOnly(2015, 1, 1);
    }
}
