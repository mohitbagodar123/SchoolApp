using School.SharedKernel.Primitives;

namespace School.Audit.Domain.Entities;

public class AuditLog : TenantEntity
{
    protected AuditLog() { }

    public Guid? ActorUserId { get; private set; }
    public string ActorRole { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string? BeforeStateJson { get; private set; }
    public string? AfterStateJson { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTimeOffset Timestamp { get; private set; }

    public static AuditLog Create(
        Guid tenantId,
        Guid? actorUserId,
        string actorRole,
        string action,
        string entityName,
        string entityId,
        string? beforeStateJson = null,
        string? afterStateJson = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? correlationId = null,
        DateTimeOffset? timestamp = null)
    {
        return new AuditLog
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            ActorUserId = actorUserId,
            ActorRole = actorRole.Trim(),
            Action = action.Trim().ToUpperInvariant(),
            EntityName = entityName.Trim(),
            EntityId = entityId.Trim(),
            BeforeStateJson = beforeStateJson,
            AfterStateJson = afterStateJson,
            IpAddress = ipAddress?.Trim(),
            UserAgent = userAgent?.Trim(),
            CorrelationId = correlationId?.Trim(),
            Timestamp = timestamp ?? DateTimeOffset.UtcNow,
            CreatedAt = timestamp ?? DateTimeOffset.UtcNow,
            UpdatedAt = timestamp ?? DateTimeOffset.UtcNow
        };
    }
}
