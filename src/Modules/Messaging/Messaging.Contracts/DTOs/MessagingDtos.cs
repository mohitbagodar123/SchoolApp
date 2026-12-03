namespace School.Messaging.Contracts.DTOs;

public record SendNotificationRequestDto(
    string Title,
    string Body,
    string Type,
    string Priority,
    string AudienceType,
    Guid? TargetId,
    List<Guid>? RecipientIds,
    DateTimeOffset? ScheduledAt,
    bool RequiresAction,
    List<string>? Attachments,
    string? TargetRoute = null,
    Dictionary<string, string>? Metadata = null,
    string? TargetRole = null);

public record NotificationDto(
    Guid Id,
    Guid SenderUserId,
    string SenderRole,
    string Title,
    string Body,
    string Type,
    string Priority,
    string AudienceType,
    Guid? TargetId,
    bool RequiresAction,
    string Status,
    int TotalRecipients,
    int DeliveredCount,
    int ReadCount,
    int FailedCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ScheduledAt);

public record DeliveryDto(
    Guid Id,
    Guid NotificationId,
    Guid RecipientId,
    string RecipientType,
    string Channel,
    string Destination,
    string Language,
    string Status,
    int AttemptCount,
    DateTimeOffset? NextAttemptAt,
    DateTimeOffset? SentAt,
    DateTimeOffset? DeliveredAt,
    DateTimeOffset? ReadAt,
    string? ErrorCode,
    string? ActionResponse);

public record NotificationStatsDto(
    Guid NotificationId,
    int Total,
    int Queued,
    int Dispatched,
    int Delivered,
    int Read,
    int Failed,
    int Dead);

public record InboxItemDto(
    Guid DeliveryId,
    Guid NotificationId,
    string Title,
    string Body,
    string Type,
    string Priority,
    string Channel,
    bool RequiresAction,
    string? ActionResponse,
    bool IsRead,
    DateTimeOffset SentAt,
    string? TargetRoute = null,
    Dictionary<string, string>? Metadata = null,
    List<string>? Attachments = null);

public record UnreadCountDto(int UnreadCount);

public record SmsUsageDto(
    Guid TenantId,
    string YearMonth,
    int CreditsCap,
    int CreditsUsed,
    int CreditsRemaining,
    int ReservedAllowance,
    double UsagePercentage,
    bool IsAtOrAbove80Percent);

public record DlrWebhookPayloadDto(
    string ProviderMessageId,
    string Destination,
    string Status,
    string? ErrorCode,
    DateTimeOffset? DeliveredAt);

public record AcknowledgeDeliveryRequestDto(
    DateTimeOffset? Timestamp);

public record SubmitActionRequestDto(
    string Response);

public record DailyDeliveryStatsDto(
    int TotalSent,
    int Delivered,
    int Failed,
    int Unread);
