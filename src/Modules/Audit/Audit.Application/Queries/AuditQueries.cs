using Microsoft.EntityFrameworkCore;
using School.Audit.Application.Common;
using School.Audit.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Audit.Application.Queries;

public record GetAuditLogsQuery(AuditLogFilterDto Filter) : IQuery<List<AuditLogDto>>;

public class GetAuditLogsQueryHandler : IQueryHandler<GetAuditLogsQuery, List<AuditLogDto>>
{
    private readonly IAuditDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetAuditLogsQueryHandler(IAuditDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<AuditLogDto>>> HandleAsync(GetAuditLogsQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<AuditLogDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var f = query.Filter;
        var q = _db.AuditLogs
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId.Value);

        if (f.ActorUserId.HasValue)
        {
            q = q.Where(a => a.ActorUserId == f.ActorUserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(f.EntityName))
        {
            q = q.Where(a => a.EntityName == f.EntityName.Trim());
        }

        if (!string.IsNullOrWhiteSpace(f.Action))
        {
            q = q.Where(a => a.Action == f.Action.Trim().ToUpperInvariant());
        }

        if (f.From.HasValue)
        {
            q = q.Where(a => a.Timestamp >= f.From.Value);
        }

        if (f.To.HasValue)
        {
            q = q.Where(a => a.Timestamp <= f.To.Value);
        }

        var page = f.Page > 0 ? f.Page : 1;
        var pageSize = f.PageSize > 0 && f.PageSize <= 200 ? f.PageSize : 50;

        var items = await q
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogDto(
                a.Id,
                a.ActorUserId,
                a.ActorRole,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.BeforeStateJson,
                a.AfterStateJson,
                a.IpAddress,
                a.CorrelationId,
                a.Timestamp))
            .ToListAsync(cancellationToken);

        return Result<List<AuditLogDto>>.Success(items);
    }
}
