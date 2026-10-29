using School.Messaging.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Messaging.Domain.Entities;

public class Delivery : TenantEntity
{
    private static readonly TimeSpan[] RetryIntervals =
    [
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(2),
        TimeSpan.FromMinutes(10),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(2)
    ];

    protected Delivery() { }

    public Guid NotificationId { get; private set; }
    public Guid RecipientId { get; private set; }
    public string RecipientType { get; private set; } = "Guardian";
    public DeliveryChannel Channel { get; private set; } = DeliveryChannel.Push;
    public string Destination { get; private set; } = string.Empty;
    public string Language { get; private set; } = "en";
    public DeliveryStatus Status { get; private set; } = DeliveryStatus.Queued;
    public int AttemptCount { get; private set; }
    public DateTimeOffset? NextAttemptAt { get; private set; }
    public string DedupeKey { get; private set; } = string.Empty;
    public string? ProviderMessageId { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? DeliveredAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ErrorDetail { get; private set; }
    public string? ActionResponse { get; private set; }
    public DateTimeOffset? ActionResponseAt { get; private set; }

    public Notification Notification { get; private set; } = null!;

    public static Delivery Create(
        Guid tenantId,
        Guid notificationId,
        Guid recipientId,
        string recipientType,
        DeliveryChannel channel,
        string destination,
        string language,
        string dedupeKey)
    {
        return new Delivery
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            NotificationId = notificationId,
            RecipientId = recipientId,
            RecipientType = recipientType,
            Channel = channel,
            Destination = destination.Trim(),
            Language = string.IsNullOrWhiteSpace(language) ? "en" : language.Trim().ToLowerInvariant(),
            Status = DeliveryStatus.Queued,
            AttemptCount = 0,
            NextAttemptAt = DateTimeOffset.UtcNow,
            DedupeKey = dedupeKey.Trim(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void MarkDispatched(string? providerMessageId, DateTimeOffset sentAt)
    {
        Status = DeliveryStatus.Dispatched;
        ProviderMessageId = providerMessageId;
        SentAt = sentAt;
        UpdatedAt = sentAt;
        ErrorCode = null;
        ErrorDetail = null;
    }

    public void MarkDelivered(DateTimeOffset deliveredAt)
    {
        Status = DeliveryStatus.Delivered;
        DeliveredAt = deliveredAt;
        UpdatedAt = deliveredAt;
    }

    public void MarkRead(DateTimeOffset readAt)
    {
        Status = DeliveryStatus.Read;
        ReadAt = readAt;
        if (!DeliveredAt.HasValue)
        {
            DeliveredAt = readAt;
        }
        UpdatedAt = readAt;
    }

    public void RecordFailure(string errorCode, string? errorDetail, DateTimeOffset now)
    {
        AttemptCount++;
        ErrorCode = errorCode;
        ErrorDetail = errorDetail;
        UpdatedAt = now;

        // COM-009: Exponential backoff of 30s, 2m, 10m, 30m, 2h (5 attempts) then dead
        if (AttemptCount >= 5)
        {
            Status = DeliveryStatus.Dead;
            NextAttemptAt = null;
        }
        else
        {
            Status = DeliveryStatus.Failed;
            var interval = RetryIntervals[Math.Min(AttemptCount - 1, RetryIntervals.Length - 1)];
            NextAttemptAt = now.Add(interval);
        }
    }

    public void RecordAction(string response, DateTimeOffset responseAt)
    {
        ActionResponse = response.Trim();
        ActionResponseAt = responseAt;
        UpdatedAt = responseAt;
    }
}
