using Microsoft.EntityFrameworkCore;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Application.Queries.Imports;

public record GetImportJobStatusQuery(Guid ImportJobId) : IQuery<ImportJobDto>;

public class GetImportJobStatusQueryHandler : IQueryHandler<GetImportJobStatusQuery, ImportJobDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetImportJobStatusQueryHandler(ITenancyDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<ImportJobDto>> HandleAsync(GetImportJobStatusQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ImportJobDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var job = await _db.ImportJobs
            .AsNoTracking()
            .Include(j => j.Errors)
            .FirstOrDefaultAsync(j => j.Id == query.ImportJobId && j.TenantId == currentTenantId, cancellationToken);

        if (job is null)
        {
            return Result<ImportJobDto>.Failure(Error.NotFound("IMPORT_NOT_FOUND", "Import job not found."));
        }

        var errorDtos = job.Errors.Select(e => new ImportRowErrorDto(
            e.Id,
            e.RowNumber,
            e.ColumnName,
            e.ErrorCode,
            e.ErrorMessage,
            e.RawValue)).ToList();

        return Result<ImportJobDto>.Success(new ImportJobDto(
            job.Id,
            job.Type,
            job.Status,
            job.FileName,
            job.TotalRows,
            job.ProcessedRows,
            job.SuccessRows,
            job.ErrorRows,
            job.IsDryRun,
            job.CreatedAt,
            job.CompletedAt,
            errorDtos));
    }
}
