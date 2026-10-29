using School.Audit.Contracts.DTOs;

namespace School.Audit.Contracts;

public interface IAuditWriter
{
    Task WriteAsync(CreateAuditEntryDto entry, CancellationToken cancellationToken = default);
    Task<List<AuditLogDto>> QueryLogsAsync(Guid tenantId, AuditLogFilterDto filter, CancellationToken cancellationToken = default);
}
