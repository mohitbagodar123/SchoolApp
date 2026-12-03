using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Contracts.DTOs;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Messaging.Application.Commands;

public record SendNotificationCommand(
    string Title,
    string Body,
    string Type,
    string Priority,
    string AudienceType,
    Guid? TargetId = null,
    List<Guid>? SpecificRecipientIds = null,
    DateTimeOffset? ScheduledAt = null,
    bool RequiresAction = false,
    List<string>? Attachments = null,
    string? TargetRoute = null,
    Dictionary<string, string>? Metadata = null,
    string? TargetRole = null) : ICommand<NotificationDto>;

public class SendNotificationCommandValidator : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(80)
            .WithMessage("Title cannot exceed 80 characters.");
        RuleFor(x => x.Body).NotEmpty().MaximumLength(500)
            .WithMessage("Body cannot exceed 500 characters.");
        RuleFor(x => x.Type).NotEmpty();
        RuleFor(x => x.Priority).NotEmpty();
        RuleFor(x => x.AudienceType).NotEmpty();
        RuleForEach(x => x.Attachments)
            .Must(url => !string.IsNullOrWhiteSpace(url) &&
                         (url.StartsWith("/api/v1/", StringComparison.OrdinalIgnoreCase) ||
                          (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                           (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))))
            .When(x => x.Attachments is not null)
            .WithMessage("Attachments must be valid HTTP(S) URLs or internal API paths.");
    }
}

public class SendNotificationCommandHandler : ICommandHandler<SendNotificationCommand, NotificationDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAudienceResolver _audienceResolver;
    private readonly ILogger<SendNotificationCommandHandler> _logger;
    private readonly IPermissionChecker? _permissionChecker;
    private readonly IRealtimeNotifier? _realtimeNotifier;

    public SendNotificationCommandHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IAudienceResolver audienceResolver,
        ILogger<SendNotificationCommandHandler> logger,
        IPermissionChecker? permissionChecker = null,
        IRealtimeNotifier? realtimeNotifier = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _audienceResolver = audienceResolver;
        _logger = logger;
        _permissionChecker = permissionChecker;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<Result<NotificationDto>> HandleAsync(SendNotificationCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<NotificationDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (!Enum.TryParse<NotificationType>(command.Type, true, out var notifType))
        {
            notifType = NotificationType.Announcement;
        }

        if (!Enum.TryParse<NotificationPriority>(command.Priority, true, out var priority))
        {
            priority = NotificationPriority.Default;
        }

        if (!Enum.TryParse<AudienceType>(command.AudienceType, true, out var audienceType))
        {
            audienceType = AudienceType.Individual;
        }

        if (audienceType is AudienceType.School or AudienceType.ClassRoom or AudienceType.Role &&
            _permissionChecker is not null &&
            !_permissionChecker.HasPermission(Permissions.MessagesSendSchool))
        {
            return Result<NotificationDto>.Failure(Error.Forbidden("INSUFFICIENT_PERMISSION", "Sending school, class, or role-wide broadcasts requires messages.send.school permission."));
        }

        var senderUserId = _currentUser.UserId ?? Guid.Empty;
        var senderRole = _currentUser.Role ?? "Teacher";

        var notification = Notification.Create(
            tenantId.Value,
            senderUserId,
            senderRole,
            notifType,
            priority,
            command.Title,
            command.Body,
            audienceType,
            command.TargetId,
            command.ScheduledAt,
            command.RequiresAction,
            command.Attachments,
            command.TargetRoute,
            command.Metadata);

        await _db.Notifications.AddAsync(notification, cancellationToken);

        // Resolve audience per COM-004
        var recipients = await _audienceResolver.ResolveAudienceAsync(
            tenantId.Value,
            audienceType,
            command.TargetId,
            command.SpecificRecipientIds,
            command.TargetRole,
            cancellationToken);

        var createdDeliveries = new List<Delivery>();
        foreach (var recipient in recipients)
        {
            DeliveryChannel channel;
            string destination;
            if (!string.IsNullOrWhiteSpace(recipient.DeviceToken))
            {
                channel = DeliveryChannel.Push;
                destination = recipient.DeviceToken!;
            }
            else if (priority == NotificationPriority.Critical && !string.IsNullOrWhiteSpace(recipient.MobileNumber))
            {
                channel = DeliveryChannel.Sms;
                destination = recipient.MobileNumber!;
            }
            else
            {
                channel = DeliveryChannel.InApp;
                destination = recipient.RecipientId.ToString();
            }

            var dedupeKey = $"{notification.Id}:{recipient.RecipientId}:{channel}";
            var delivery = Delivery.Create(
                tenantId.Value,
                notification.Id,
                recipient.RecipientId,
                recipient.RecipientType,
                channel,
                destination,
                recipient.PreferredLanguage,
                dedupeKey);

            if (channel == DeliveryChannel.InApp)
            {
                delivery.MarkDelivered(DateTimeOffset.UtcNow);
            }

            notification.AddDelivery(delivery);
            createdDeliveries.Add(delivery);
            await _db.Deliveries.AddAsync(delivery, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (_realtimeNotifier != null && notification.Status != NotificationStatus.Scheduled)
        {
            foreach (var delivery in createdDeliveries)
            {
                var item = new InboxItemDto(
                    delivery.Id,
                    notification.Id,
                    notification.Title,
                    notification.Body,
                    notification.Type.ToString(),
                    notification.Priority.ToString(),
                    delivery.Channel.ToString(),
                    notification.RequiresAction,
                    delivery.ActionResponse,
                    delivery.ReadAt != null,
                    delivery.SentAt ?? delivery.CreatedAt,
                    notification.TargetRoute,
                    notification.Metadata,
                    notification.Attachments);
                await _realtimeNotifier.NotifyUserAsync(tenantId.Value, delivery.RecipientId, item, cancellationToken);
            }
        }

        var dto = new NotificationDto(
            notification.Id,
            notification.SenderUserId,
            notification.SenderRole,
            notification.Title,
            notification.Body,
            notification.Type.ToString(),
            notification.Priority.ToString(),
            notification.AudienceType.ToString(),
            notification.TargetId,
            notification.RequiresAction,
            notification.Status.ToString(),
            recipients.Count,
            0,
            0,
            0,
            notification.CreatedAt,
            notification.ScheduledAt);

        return Result<NotificationDto>.Success(dto);
    }
}

public record AcknowledgeDeliveryCommand(Guid DeliveryId, DateTimeOffset? Timestamp = null) : ICommand<bool>;

public class AcknowledgeDeliveryCommandHandler : ICommandHandler<AcknowledgeDeliveryCommand, bool>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;

    public AcknowledgeDeliveryCommandHandler(IMessagingDbContext db, ITenantContext tenantContext, ICurrentUser? currentUser = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<bool>> HandleAsync(AcknowledgeDeliveryCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var delivery = await _db.Deliveries.FirstOrDefaultAsync(
            d => d.Id == command.DeliveryId && d.TenantId == tenantId.Value,
            cancellationToken);

        if (delivery == null)
        {
            return Result<bool>.Failure(Error.NotFound("DELIVERY_NOT_FOUND", "Delivery record not found."));
        }

        if (_currentUser is { IsAuthenticated: true } &&
            !string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
            delivery.RecipientId != _currentUser.UserId)
        {
            return Result<bool>.Failure(Error.Forbidden("ACCESS_DENIED", "Cannot acknowledge another recipient's delivery."));
        }

        delivery.MarkDelivered(command.Timestamp ?? DateTimeOffset.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record ReadNotificationCommand(Guid DeliveryId, DateTimeOffset? Timestamp = null) : ICommand<bool>;

public class ReadNotificationCommandHandler : ICommandHandler<ReadNotificationCommand, bool>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;

    public ReadNotificationCommandHandler(IMessagingDbContext db, ITenantContext tenantContext, ICurrentUser? currentUser = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<bool>> HandleAsync(ReadNotificationCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var delivery = await _db.Deliveries.FirstOrDefaultAsync(
            d => d.Id == command.DeliveryId && d.TenantId == tenantId.Value,
            cancellationToken);

        if (delivery == null)
        {
            return Result<bool>.Failure(Error.NotFound("DELIVERY_NOT_FOUND", "Delivery record not found."));
        }

        if (_currentUser is { IsAuthenticated: true } &&
            !string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
            delivery.RecipientId != _currentUser.UserId)
        {
            return Result<bool>.Failure(Error.Forbidden("ACCESS_DENIED", "Cannot mark another recipient's notification as read."));
        }

        delivery.MarkRead(command.Timestamp ?? DateTimeOffset.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record SubmitDeliveryActionCommand(Guid DeliveryId, string Response) : ICommand<bool>;

public class SubmitDeliveryActionCommandHandler : ICommandHandler<SubmitDeliveryActionCommand, bool>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;

    public SubmitDeliveryActionCommandHandler(IMessagingDbContext db, ITenantContext tenantContext, ICurrentUser? currentUser = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<bool>> HandleAsync(SubmitDeliveryActionCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var delivery = await _db.Deliveries.FirstOrDefaultAsync(
            d => d.Id == command.DeliveryId && d.TenantId == tenantId.Value,
            cancellationToken);

        if (delivery == null)
        {
            return Result<bool>.Failure(Error.NotFound("DELIVERY_NOT_FOUND", "Delivery record not found."));
        }

        if (_currentUser is { IsAuthenticated: true } &&
            !string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
            delivery.RecipientId != _currentUser.UserId)
        {
            return Result<bool>.Failure(Error.Forbidden("ACCESS_DENIED", "Cannot submit action response for another recipient."));
        }

        delivery.RecordAction(command.Response, DateTimeOffset.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record ProcessSmsDlrCommand(
    string ProviderMessageId,
    string Status,
    string? ErrorCode = null,
    DateTimeOffset? DeliveredAt = null) : ICommand<bool>;

public class ProcessSmsDlrCommandHandler : ICommandHandler<ProcessSmsDlrCommand, bool>
{
    private readonly IMessagingDbContext _db;
    private readonly ISystemScope _systemScope;

    public ProcessSmsDlrCommandHandler(IMessagingDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<Result<bool>> HandleAsync(ProcessSmsDlrCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.ProviderMessageId))
        {
            return Result<bool>.Failure(Error.Validation("PROVIDER_MSG_ID_REQUIRED", "ProviderMessageId is required."));
        }

        using var scope = _systemScope.Begin("SMS DLR webhook callback");

        var delivery = await _db.Deliveries
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.ProviderMessageId == command.ProviderMessageId.Trim(), cancellationToken);

        if (delivery is null)
        {
            return Result<bool>.Failure(Error.NotFound("DELIVERY_NOT_FOUND", "Delivery record not found for provider message ID."));
        }

        var now = command.DeliveredAt ?? DateTimeOffset.UtcNow;
        if (string.Equals(command.Status, "Delivered", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(command.Status, "DELIVRD", StringComparison.OrdinalIgnoreCase))
        {
            delivery.MarkDelivered(now);
        }
        else
        {
            delivery.RecordFailure(command.ErrorCode ?? "DLR_FAILED", $"Provider reported status: {command.Status}", now);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}

public record MarkAllNotificationsReadCommand : ICommand<int>;

public class MarkAllNotificationsReadCommandHandler : ICommandHandler<MarkAllNotificationsReadCommand, int>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public MarkAllNotificationsReadCommandHandler(IMessagingDbContext db, ITenantContext tenantContext, ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<int>> HandleAsync(MarkAllNotificationsReadCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var userId = _currentUser.UserId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty || !userId.HasValue || userId.Value == Guid.Empty)
        {
            return Result<int>.Success(0);
        }

        var unread = await _db.Deliveries
            .Where(d => d.TenantId == tenantId.Value && d.RecipientId == userId.Value && d.ReadAt == null)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var delivery in unread)
        {
            delivery.MarkRead(now);
        }

        if (unread.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result<int>.Success(unread.Count);
    }
}
