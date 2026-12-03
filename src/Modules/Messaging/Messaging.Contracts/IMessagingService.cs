using School.Messaging.Contracts.DTOs;

namespace School.Messaging.Contracts;

public interface IMessagingService
{
    Task<NotificationDto?> SendDirectAlertAsync(
        Guid tenantId,
        string recipientType,
        Guid recipientId,
        string title,
        string body,
        string templateKey,
        Dictionary<string, string> variables,
        bool isCritical = false,
        CancellationToken cancellationToken = default);

    Task<NotificationDto?> SendSectionNotificationAsync(
        Guid tenantId,
        Guid sectionId,
        string title,
        string body,
        List<string>? attachments = null,
        string? targetRoute = null,
        CancellationToken cancellationToken = default);

    Task<NotificationDto?> SendRoleNotificationAsync(
        Guid tenantId,
        string role,
        string title,
        string body,
        string type = "Announcement",
        string? targetRoute = null,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default);

    Task<NotificationDto?> SendTargetedNotificationAsync(
        Guid tenantId,
        string title,
        string body,
        string type,
        string priority,
        string audienceType,
        Guid? targetId = null,
        List<Guid>? specificRecipientIds = null,
        string? targetRoute = null,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default);

    Task<List<InboxItemDto>> GetInboxAsync(
        Guid tenantId,
        Guid userId,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    Task<NotificationStatsDto?> GetNotificationStatsAsync(
        Guid tenantId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task<SmsUsageDto> GetSmsUsageAsync(
        Guid tenantId,
        string? yearMonth = null,
        CancellationToken cancellationToken = default);

    Task<DailyDeliveryStatsDto> GetDailyDeliveryStatsAsync(
        Guid tenantId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task<bool> AcknowledgeDeliveryAsync(
        Guid tenantId,
        Guid deliveryId,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken = default);

    Task<bool> RecordMessageReadAsync(
        Guid tenantId,
        Guid deliveryId,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken = default);

    Task<bool> SubmitActionResponseAsync(
        Guid tenantId,
        Guid deliveryId,
        string response,
        CancellationToken cancellationToken = default);
}
