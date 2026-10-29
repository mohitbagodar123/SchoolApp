using School.Attendance.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public class ProcessedSyncOp : TenantEntity
{
    protected ProcessedSyncOp() { }

    public Guid OpId { get; private set; }
    public string EntityType { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public SyncOpStatus Status { get; private set; }
    public string? ResultJson { get; private set; }
    public long? ServerSyncSeq { get; private set; }
    public DateTimeOffset ClientTimestamp { get; private set; }

    public static ProcessedSyncOp Create(
        Guid tenantId,
        Guid opId,
        string entityType,
        string action,
        SyncOpStatus status,
        DateTimeOffset clientTimestamp,
        string? resultJson = null,
        long? serverSyncSeq = null)
    {
        return new ProcessedSyncOp
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            OpId = opId,
            EntityType = entityType,
            Action = action,
            Status = status,
            ClientTimestamp = clientTimestamp,
            ResultJson = resultJson,
            ServerSyncSeq = serverSyncSeq,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }
}
