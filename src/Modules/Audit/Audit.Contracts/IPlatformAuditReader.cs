namespace School.Audit.Contracts;

public record PlatformAuditLoginEntryDto(
    Guid Id,
    Guid TenantId,
    Guid? ActorUserId,
    string ActorRole,
    string Action,
    string? AfterStateJson,
    string? IpAddress,
    DateTimeOffset Timestamp);

public interface IPlatformAuditReader
{
    Task<List<PlatformAuditLoginEntryDto>> GetRecentLoginEventsAsync(
        Guid? tenantId = null,
        string? role = null,
        string? action = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    Task<int> GetLoginCountSinceAsync(
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken = default);
}
