using School.Messaging.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Messaging.Domain.Entities;

public class Notification : TenantEntity
{
    private readonly List<Delivery> _deliveries = [];

    protected Notification() { }

    public Guid SenderUserId { get; private set; }
    public string SenderRole { get; private set; } = string.Empty;
    public NotificationType Type { get; private set; } = NotificationType.Announcement;
    public NotificationPriority Priority { get; private set; } = NotificationPriority.Default;
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public AudienceType AudienceType { get; private set; } = AudienceType.Individual;
    public Guid? TargetId { get; private set; }
    public DateTimeOffset? ScheduledAt { get; private set; }
    public bool RequiresAction { get; private set; }
    public NotificationStatus Status { get; private set; } = NotificationStatus.Draft;
    public List<string> Attachments { get; private set; } = [];
    public string? TargetRoute { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; } = [];

    public IReadOnlyCollection<Delivery> Deliveries => _deliveries.AsReadOnly();

    public static Notification Create(
        Guid tenantId,
        Guid senderUserId,
        string senderRole,
        NotificationType type,
        NotificationPriority priority,
        string title,
        string body,
        AudienceType audienceType,
        Guid? targetId = null,
        DateTimeOffset? scheduledAt = null,
        bool requiresAction = false,
        List<string>? attachments = null,
        string? targetRoute = null,
        Dictionary<string, string>? metadata = null)
    {
        var notification = new Notification
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            SenderUserId = senderUserId,
            SenderRole = senderRole.Trim(),
            Type = type,
            Priority = priority,
            Title = title.Trim(),
            Body = body.Trim(),
            AudienceType = audienceType,
            TargetId = targetId,
            ScheduledAt = scheduledAt,
            RequiresAction = requiresAction,
            Status = scheduledAt.HasValue && scheduledAt.Value > DateTimeOffset.UtcNow
                ? NotificationStatus.Scheduled
                : NotificationStatus.Draft,
            Attachments = attachments ?? [],
            TargetRoute = string.IsNullOrWhiteSpace(targetRoute) ? null : targetRoute.Trim(),
            Metadata = metadata ?? [],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        return notification;
    }

    public void AddDelivery(Delivery delivery)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        _deliveries.Add(delivery);
    }

    public void MarkProcessing()
    {
        Status = NotificationStatus.Processing;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkCompleted()
    {
        Status = NotificationStatus.Completed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        if (Status == NotificationStatus.Processing || Status == NotificationStatus.Completed)
        {
            throw new InvalidOperationException("Cannot cancel an in-progress or completed notification.");
        }
        Status = NotificationStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
