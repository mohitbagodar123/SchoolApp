namespace School.Audit.Contracts.DTOs;

public record AuditLogDto(
    Guid Id,
    Guid? ActorUserId,
    string ActorRole,
    string Action,
    string EntityName,
    string EntityId,
    string? BeforeStateJson,
    string? AfterStateJson,
    string? IpAddress,
    string? CorrelationId,
    DateTimeOffset Timestamp);

public record CreateAuditEntryDto(
    Guid TenantId,
    Guid? ActorUserId,
    string ActorRole,
    string Action,
    string EntityName,
    string EntityId,
    string? BeforeStateJson = null,
    string? AfterStateJson = null,
    string? IpAddress = null,
    string? UserAgent = null,
    string? CorrelationId = null);

public record AuditLogFilterDto(
    Guid? ActorUserId = null,
    string? EntityName = null,
    string? Action = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = 50);
