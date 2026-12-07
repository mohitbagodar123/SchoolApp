using School.SharedKernel.Primitives;

namespace School.Messaging.Domain.Entities;

public class ConcernMessage : TenantEntity
{
    protected ConcernMessage() { }

    public Guid ConcernId { get; private set; }
    public Guid OperationId { get; private set; }
    public Guid SenderUserId { get; private set; }
    public string SenderRole { get; private set; } = string.Empty;
    public string SenderDisplayName { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public List<string> AttachmentUrls { get; private set; } = [];
    public bool IsInternalNote { get; private set; }
    public bool IsSystemEvent { get; private set; }

    public Concern Concern { get; private set; } = null!;

    public static ConcernMessage Create(
        Guid tenantId,
        Guid concernId,
        Guid operationId,
        Guid senderUserId,
        string senderRole,
        string senderDisplayName,
        string body,
        List<string>? attachmentUrls = null,
        bool isInternalNote = false,
        bool isSystemEvent = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(senderRole);
        ArgumentException.ThrowIfNullOrWhiteSpace(senderDisplayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(body);

        var now = DateTimeOffset.UtcNow;
        return new ConcernMessage
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            ConcernId = concernId,
            OperationId = operationId == Guid.Empty ? Guid.CreateVersion7() : operationId,
            SenderUserId = senderUserId,
            SenderRole = senderRole.Trim(),
            SenderDisplayName = senderDisplayName.Trim(),
            Body = body.Trim(),
            AttachmentUrls = attachmentUrls ?? [],
            IsInternalNote = isInternalNote,
            IsSystemEvent = isSystemEvent,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = senderUserId
        };
    }
}
