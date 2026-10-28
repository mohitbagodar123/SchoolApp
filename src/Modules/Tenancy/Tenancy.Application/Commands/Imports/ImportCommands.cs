using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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
    bool IsDryRun = true) : ICommand<ImportJobDto>;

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

    public UploadImportFileCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ICsvImportParser csvParser,
        ILogger<UploadImportFileCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _csvParser = csvParser;
        _logger = logger;
    }

    public async Task<Result<ImportJobDto>> HandleAsync(UploadImportFileCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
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

        if (command.IsDryRun)
        {
            importJob.MarkDryRunCompleted(parseResult.TotalRows, successRows, errorRows);
        }
        else
        {
            importJob.MarkImportCompleted(parseResult.TotalRows, successRows, errorRows);
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Import job {JobId} ({Type}) finished dry run. Total: {Total}, Errors: {Errors}",
            importJob.Id, importJob.Type, parseResult.TotalRows, errorRows);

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
            errorDtos));
    }
}

public record CommitImportCommand(Guid ImportJobId) : ICommand<bool>;

public class CommitImportCommandHandler : ICommandHandler<CommitImportCommand, bool>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IOutboxWriter _outbox;
    private readonly ILogger<CommitImportCommandHandler> _logger;

    public CommitImportCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        IOutboxWriter outbox,
        ILogger<CommitImportCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _outbox = outbox;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(CommitImportCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var job = await _db.ImportJobs
            .FirstOrDefaultAsync(j => j.Id == command.ImportJobId && j.TenantId == currentTenantId, cancellationToken);

        if (job is null)
        {
            return Result<bool>.Failure(Error.NotFound("IMPORT_NOT_FOUND", "Import job not found."));
        }

        // Per TEN-006: commit is allowed only after a dry-run with zero blocking errors
        if (job.Status == "DryRunFailed" || job.ErrorRows > 0)
        {
            return Result<bool>.Failure(Error.Conflict("IMPORT_HAS_ERRORS",
                $"Cannot commit import with {job.ErrorRows} unresolved errors. Please fix errors and re-upload."));
        }

        if (job.Status != "DryRunCompleted")
        {
            return Result<bool>.Failure(Error.Conflict("INVALID_STATUS",
                $"Import job is in status '{job.Status}'. Only 'DryRunCompleted' jobs can be committed."));
        }

        job.Status = "Completed";
        job.CompletedAt = DateTimeOffset.UtcNow;
        job.UpdatedAt = DateTimeOffset.UtcNow;

        // Fire outbox domain event for consumers to sync records
        await _outbox.EnqueueAsync(
            new ImportJobCommittedDomainEvent(currentTenantId, job.Id, job.Type, job.TotalRows),
            tenantId: currentTenantId,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Import job {JobId} ({Type}) committed successfully with {Count} rows",
            job.Id, job.Type, job.TotalRows);

        return Result<bool>.Success(true);
    }
}
