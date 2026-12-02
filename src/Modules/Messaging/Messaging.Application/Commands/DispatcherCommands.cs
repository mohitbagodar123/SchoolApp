using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Messaging.Application.Commands;

public record DispatchDeliveriesCommand(int BatchSize = 100) : ICommand<int>;

public class DispatchDeliveriesCommandHandler : ICommandHandler<DispatchDeliveriesCommand, int>
{
    private readonly IMessagingDbContext _db;
    private readonly IPushGateway _pushGateway;
    private readonly ISmsGateway _smsGateway;
    private readonly IDeviceTokenRegistry _deviceTokenRegistry;
    private readonly IStudentDirectory _studentDirectory;
    private readonly IGuardianLinks _guardianLinks;
    private readonly ILogger<DispatchDeliveriesCommandHandler> _logger;

    public DispatchDeliveriesCommandHandler(
        IMessagingDbContext db,
        IPushGateway pushGateway,
        ISmsGateway smsGateway,
        IDeviceTokenRegistry deviceTokenRegistry,
        IStudentDirectory studentDirectory,
        IGuardianLinks guardianLinks,
        ILogger<DispatchDeliveriesCommandHandler> logger)
    {
        _db = db;
        _pushGateway = pushGateway;
        _smsGateway = smsGateway;
        _deviceTokenRegistry = deviceTokenRegistry;
        _studentDirectory = studentDirectory;
        _guardianLinks = guardianLinks;
        _logger = logger;
    }

    public async Task<Result<int>> HandleAsync(DispatchDeliveriesCommand command, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        // Fetch queued or retryable deliveries, prioritized by Critical -> Default -> Bulk per COM-005
        var deliveries = await _db.Deliveries
            .Include(d => d.Notification)
            .Where(d => d.Status == DeliveryStatus.Queued ||
                       (d.Status == DeliveryStatus.Failed && d.NextAttemptAt <= now))
            .OrderBy(d => d.Notification.Priority)
            .ThenBy(d => d.CreatedAt)
            .Take(command.BatchSize)
            .ToListAsync(cancellationToken);

        if (deliveries.Count == 0)
        {
            return Result<int>.Success(0);
        }

        var processedCount = 0;

        foreach (var delivery in deliveries)
        {
            var isCritical = delivery.Notification.Priority == NotificationPriority.Critical;

            if (delivery.Channel == DeliveryChannel.Push)
            {
                var data = new Dictionary<string, string>
                {
                    ["notificationId"] = delivery.NotificationId.ToString(),
                    ["deliveryId"] = delivery.Id.ToString(),
                    ["type"] = delivery.Notification.Type.ToString()
                };
                if (!string.IsNullOrWhiteSpace(delivery.Notification.TargetRoute))
                {
                    data["targetRoute"] = delivery.Notification.TargetRoute;
                }
                foreach (var kvp in delivery.Notification.Metadata)
                {
                    data[kvp.Key] = kvp.Value;
                }

                var pushResult = await _pushGateway.SendPushAsync(
                    delivery.TenantId,
                    delivery.Destination,
                    delivery.Notification.Title,
                    delivery.Notification.Body,
                    data,
                    cancellationToken);

                if (pushResult.Success)
                {
                    delivery.MarkDispatched(pushResult.ProviderMessageId, now);
                    processedCount++;
                }
                else if (pushResult.IsUnregistered)
                {
                    // COM-010: Invalidate token immediately when FCM returns UNREGISTERED
                    await _deviceTokenRegistry.InvalidateDeviceTokenAsync(delivery.TenantId, delivery.Destination, cancellationToken);
                    delivery.RecordFailure("UNREGISTERED", "Device token unregistered.", now);

                    // Check if guardian mobile is available for immediate SMS fallback
                    var guardians = await _guardianLinks.GetGuardiansForStudentAsync(delivery.TenantId, delivery.Notification.TargetId ?? Guid.Empty, cancellationToken);
                    var matchedGuardian = guardians.FirstOrDefault(g => g.GuardianId == delivery.RecipientId);
                    if (matchedGuardian != null && !string.IsNullOrWhiteSpace(matchedGuardian.Mobile))
                    {
                        var smsDedupe = $"{delivery.DedupeKey}:sms_unreg_fallback";
                        var alreadyQueued = await _db.Deliveries.AnyAsync(d => d.TenantId == delivery.TenantId && d.DedupeKey == smsDedupe, cancellationToken);
                        if (!alreadyQueued)
                        {
                            var smsFallback = Delivery.Create(
                                delivery.TenantId,
                                delivery.NotificationId,
                                delivery.RecipientId,
                                delivery.RecipientType,
                                DeliveryChannel.Sms,
                                matchedGuardian.Mobile,
                                delivery.Language,
                                smsDedupe);
                            await _db.Deliveries.AddAsync(smsFallback, cancellationToken);
                        }
                    }
                }
                else
                {
                    delivery.RecordFailure(pushResult.ErrorCode ?? "PUSH_ERROR", pushResult.ErrorDetail, now);
                }
            }
            else if (delivery.Channel == DeliveryChannel.Sms)
            {
                var yearMonth = now.ToString("yyyy-MM");
                var ledger = await _db.SmsLedgers.FirstOrDefaultAsync(
                    l => l.TenantId == delivery.TenantId && l.YearMonth == yearMonth,
                    cancellationToken);

                if (ledger == null)
                {
                    ledger = SmsLedger.Create(delivery.TenantId, yearMonth);
                    await _db.SmsLedgers.AddAsync(ledger, cancellationToken);
                }

                // COM-008: Check monthly SMS cap and reserved allowance
                if (!ledger.TryConsume(1, isCritical))
                {
                    _logger.LogWarning("Tenant {TenantId} exceeded SMS cap for {YearMonth}.", delivery.TenantId, yearMonth);
                    delivery.RecordFailure("SMS_CAP_REACHED", "Tenant monthly SMS credit cap reached.", now);
                    continue;
                }

                var templateKey = delivery.Notification.Type switch
                {
                    NotificationType.AbsenceAlert => "absence_alert",
                    NotificationType.AbsenceCorrection => "absence_correction",
                    NotificationType.MarksPublished => "marks_published",
                    NotificationType.ReportCardAvailable => "report_card_ready",
                    _ => "general_circular"
                };

                var template = await _db.MessageTemplates.FirstOrDefaultAsync(
                    t => t.TenantId == delivery.TenantId && t.TemplateKey == templateKey,
                    cancellationToken) ?? MessageTemplate.CreateStandardDltTemplates(delivery.TenantId).First(t => t.TemplateKey == templateKey);

                var smsResult = await _smsGateway.SendSmsAsync(
                    delivery.TenantId,
                    delivery.Destination,
                    template.DltTemplateId,
                    template.DltPrincipalEntityId,
                    template.DltHeaderId,
                    delivery.Notification.Body,
                    cancellationToken);

                if (smsResult.Success)
                {
                    delivery.MarkDispatched(smsResult.ProviderMessageId, now);
                    processedCount++;
                }
                else
                {
                    delivery.RecordFailure(smsResult.ErrorCode ?? "SMS_ERROR", smsResult.ErrorDetail, now);
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(processedCount);
    }
}

public record ProcessSmsFallbackCommand : ICommand<int>;

public class ProcessSmsFallbackCommandHandler : ICommandHandler<ProcessSmsFallbackCommand, int>
{
    private readonly IMessagingDbContext _db;
    private readonly ISchoolSettingsService _schoolSettingsService;
    private readonly IGuardianLinks _guardianLinks;
    private readonly ILogger<ProcessSmsFallbackCommandHandler> _logger;

    public ProcessSmsFallbackCommandHandler(
        IMessagingDbContext db,
        ISchoolSettingsService schoolSettingsService,
        IGuardianLinks guardianLinks,
        ILogger<ProcessSmsFallbackCommandHandler> logger)
    {
        _db = db;
        _schoolSettingsService = schoolSettingsService;
        _guardianLinks = guardianLinks;
        _logger = logger;
    }

    public async Task<Result<int>> HandleAsync(ProcessSmsFallbackCommand command, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var threeMinutesAgo = now.AddMinutes(-3);

        // ATT-012: Check absence alerts sent >= 3 minutes ago where push delivery has not been acknowledged
        var unackedPushDeliveries = await _db.Deliveries
            .Include(d => d.Notification)
            .Where(d => d.Notification.Type == NotificationType.AbsenceAlert &&
                        d.Channel == DeliveryChannel.Push &&
                        d.Status == DeliveryStatus.Dispatched &&
                        d.SentAt.HasValue && d.SentAt.Value <= threeMinutesAgo &&
                        !d.DeliveredAt.HasValue)
            .Take(50)
            .ToListAsync(cancellationToken);

        var queuedFallbackCount = 0;

        foreach (var pushDelivery in unackedPushDeliveries)
        {
            var settings = await _schoolSettingsService.GetSettingsAsync(pushDelivery.TenantId, cancellationToken);
            if (settings == null || !settings.SmsFallbackEnabled)
            {
                continue;
            }

            var fallbackDedupeKey = $"{pushDelivery.DedupeKey}:sms_3min_fallback";
            var alreadyExists = await _db.Deliveries.AnyAsync(
                d => d.TenantId == pushDelivery.TenantId && d.DedupeKey == fallbackDedupeKey,
                cancellationToken);

            if (alreadyExists)
            {
                continue;
            }

            var guardians = await _guardianLinks.GetGuardiansForStudentAsync(
                pushDelivery.TenantId,
                pushDelivery.Notification.TargetId ?? Guid.Empty,
                cancellationToken);

            var matchedGuardian = guardians.FirstOrDefault(g => g.GuardianId == pushDelivery.RecipientId);
            if (matchedGuardian == null || string.IsNullOrWhiteSpace(matchedGuardian.Mobile))
            {
                continue;
            }

            var smsFallback = Delivery.Create(
                pushDelivery.TenantId,
                pushDelivery.NotificationId,
                pushDelivery.RecipientId,
                pushDelivery.RecipientType,
                DeliveryChannel.Sms,
                matchedGuardian.Mobile,
                pushDelivery.Language,
                fallbackDedupeKey);

            await _db.Deliveries.AddAsync(smsFallback, cancellationToken);
            queuedFallbackCount++;
        }

        if (queuedFallbackCount > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result<int>.Success(queuedFallbackCount);
    }
}
