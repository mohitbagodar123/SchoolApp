using School.Audit.Application.Commands;
using School.Audit.Application.Queries;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Audit.Infrastructure.Services;

public class AuditWriter : IAuditWriter
{
    private readonly ICommandHandler<RecordAuditEntryCommand, Guid> _recordHandler;
    private readonly IQueryHandler<GetAuditLogsQuery, List<AuditLogDto>> _queryHandler;
    private readonly ITenantContext _tenantContext;

    public AuditWriter(
        ICommandHandler<RecordAuditEntryCommand, Guid> recordHandler,
        IQueryHandler<GetAuditLogsQuery, List<AuditLogDto>> queryHandler,
        ITenantContext tenantContext)
    {
        _recordHandler = recordHandler;
        _queryHandler = queryHandler;
        _tenantContext = tenantContext;
    }

    public async Task WriteAsync(CreateAuditEntryDto entry, CancellationToken cancellationToken = default)
    {
        await _recordHandler.HandleAsync(new RecordAuditEntryCommand(entry), cancellationToken);
    }

    public async Task<List<AuditLogDto>> QueryLogsAsync(Guid tenantId, AuditLogFilterDto filter, CancellationToken cancellationToken = default)
    {
        if (_tenantContext.TenantId != tenantId)
        {
            return [];
        }

        var result = await _queryHandler.HandleAsync(new GetAuditLogsQuery(filter), cancellationToken);
        return result.IsSuccess ? result.Value : [];
    }
}
