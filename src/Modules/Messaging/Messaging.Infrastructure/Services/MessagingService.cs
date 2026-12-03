using Microsoft.EntityFrameworkCore;
using School.Messaging.Application.Commands;
using School.Messaging.Application.Common;
using School.Messaging.Application.Queries;
using School.Messaging.Contracts;
using School.Messaging.Contracts.DTOs;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Messaging.Infrastructure.Services;

public class MessagingService : IMessagingService
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICommandHandler<SendNotificationCommand, NotificationDto> _sendHandler;
    private readonly ICommandHandler<AcknowledgeDeliveryCommand, bool> _ackHandler;
    private readonly ICommandHandler<ReadNotificationCommand, bool> _readHandler;
    private readonly ICommandHandler<SubmitDeliveryActionCommand, bool> _actionHandler;
    private readonly IQueryHandler<GetInboxQuery, List<InboxItemDto>> _inboxHandler;
    private readonly IQueryHandler<GetNotificationStatsQuery, NotificationStatsDto> _statsHandler;
    private readonly IQueryHandler<GetSmsUsageQuery, SmsUsageDto> _smsUsageHandler;

    public MessagingService(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICommandHandler<SendNotificationCommand, NotificationDto> sendHandler,
        ICommandHandler<AcknowledgeDeliveryCommand, bool> ackHandler,
        ICommandHandler<ReadNotificationCommand, bool> readHandler,
        ICommandHandler<SubmitDeliveryActionCommand, bool> actionHandler,
        IQueryHandler<GetInboxQuery, List<InboxItemDto>> inboxHandler,
        IQueryHandler<GetNotificationStatsQuery, NotificationStatsDto> statsHandler,
        IQueryHandler<GetSmsUsageQuery, SmsUsageDto> smsUsageHandler)
    {
        _db = db;
        _tenantContext = tenantContext;
        _sendHandler = sendHandler;
        _ackHandler = ackHandler;
        _readHandler = readHandler;
        _actionHandler = actionHandler;
        _inboxHandler = inboxHandler;
        _statsHandler = statsHandler;
        _smsUsageHandler = smsUsageHandler;
    }

    public async Task<NotificationDto?> SendSectionNotificationAsync(
        Guid tenantId,
        Guid sectionId,
        string title,
        string body,
        List<string>? attachments = null,
        string? targetRoute = null,
        CancellationToken cancellationToken = default)
    {
        var command = new SendNotificationCommand(
            Title: title.Length > 80 ? title[..80] : title,
            Body: body.Length > 500 ? body[..500] : body,
            Type: "Announcement",
            Priority: "Default",
            AudienceType: "Section",
            TargetId: sectionId,
            Attachments: attachments,
            TargetRoute: targetRoute);

        var result = await _sendHandler.HandleAsync(command, cancellationToken).ConfigureAwait(false);
        return result.IsSuccess ? result.Value : null;
    }

    public async Task<NotificationDto?> SendDirectAlertAsync(
        Guid tenantId,
        string recipientType,
        Guid recipientId,
        string title,
        string body,
        string templateKey,
        Dictionary<string, string> variables,
        bool isCritical = false,
        CancellationToken cancellationToken = default)
    {
        var priority = isCritical ? "Critical" : "Default";
        var command = new SendNotificationCommand(
            title,
            body,
            "DirectAlert",
            priority,
            "Individual",
            SpecificRecipientIds: [recipientId]);

        var result = await _sendHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess ? result.Value : null;
    }

    public async Task<NotificationDto?> SendRoleNotificationAsync(
        Guid tenantId,
        string role,
        string title,
        string body,
        string type = "Announcement",
        string? targetRoute = null,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var command = new SendNotificationCommand(
            Title: title.Length > 80 ? title[..80] : title,
            Body: body.Length > 500 ? body[..500] : body,
            Type: type,
            Priority: "Default",
            AudienceType: "Role",
            TargetRoute: targetRoute,
            Metadata: metadata,
            TargetRole: role);

        var result = await _sendHandler.HandleAsync(command, cancellationToken).ConfigureAwait(false);
        return result.IsSuccess ? result.Value : null;
    }

    public async Task<NotificationDto?> SendTargetedNotificationAsync(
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
        CancellationToken cancellationToken = default)
    {
        var command = new SendNotificationCommand(
            Title: title.Length > 80 ? title[..80] : title,
            Body: body.Length > 500 ? body[..500] : body,
            Type: type,
            Priority: priority,
            AudienceType: audienceType,
            TargetId: targetId,
            SpecificRecipientIds: specificRecipientIds,
            TargetRoute: targetRoute,
            Metadata: metadata);

        var result = await _sendHandler.HandleAsync(command, cancellationToken).ConfigureAwait(false);
        return result.IsSuccess ? result.Value : null;
    }

    public async Task<List<InboxItemDto>> GetInboxAsync(
        Guid tenantId,
        Guid userId,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await _inboxHandler.HandleAsync(new GetInboxQuery(page, pageSize), cancellationToken);
        return result.IsSuccess ? result.Value : [];
    }

    public async Task<NotificationStatsDto?> GetNotificationStatsAsync(
        Guid tenantId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var result = await _statsHandler.HandleAsync(new GetNotificationStatsQuery(notificationId), cancellationToken);
        return result.IsSuccess ? result.Value : null;
    }

    public async Task<SmsUsageDto> GetSmsUsageAsync(
        Guid tenantId,
        string? yearMonth = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _smsUsageHandler.HandleAsync(new GetSmsUsageQuery(yearMonth), cancellationToken);
        return result.IsSuccess ? result.Value : new SmsUsageDto(tenantId, yearMonth ?? "", 5000, 0, 5000, 500, 0, false);
    }

    public async Task<DailyDeliveryStatsDto> GetDailyDeliveryStatsAsync(
        Guid tenantId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var end = new DateTimeOffset(date.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        var deliveries = await _db.Deliveries
            .AsNoTracking()
            .Where(d => d.TenantId == tenantId && d.CreatedAt >= start && d.CreatedAt < end)
            .ToListAsync(cancellationToken);

        int total = deliveries.Count;
        int delivered = deliveries.Count(d => d.Status == DeliveryStatus.Delivered || d.Status == DeliveryStatus.Read);
        int failed = deliveries.Count(d => d.Status == DeliveryStatus.Failed || d.Status == DeliveryStatus.Dead);
        int unread = deliveries.Count(d => d.DeliveredAt.HasValue && !d.ReadAt.HasValue);

        return new DailyDeliveryStatsDto(total, delivered, failed, unread);
    }

    public async Task<bool> AcknowledgeDeliveryAsync(
        Guid tenantId,
        Guid deliveryId,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken = default)
    {
        var result = await _ackHandler.HandleAsync(new AcknowledgeDeliveryCommand(deliveryId, timestamp), cancellationToken);
        return result.IsSuccess && result.Value;
    }

    public async Task<bool> RecordMessageReadAsync(
        Guid tenantId,
        Guid deliveryId,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken = default)
    {
        var result = await _readHandler.HandleAsync(new ReadNotificationCommand(deliveryId, timestamp), cancellationToken);
        return result.IsSuccess && result.Value;
    }

    public async Task<bool> SubmitActionResponseAsync(
        Guid tenantId,
        Guid deliveryId,
        string response,
        CancellationToken cancellationToken = default)
    {
        var result = await _actionHandler.HandleAsync(new SubmitDeliveryActionCommand(deliveryId, response), cancellationToken);
        return result.IsSuccess && result.Value;
    }
}
