using Microsoft.EntityFrameworkCore;
using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Messaging.Application.Commands;

public record DispatchDeliveriesCommand(int BatchSize = 100) : ICommand<int>;

public class DispatchDeliveriesCommandHandler : ICommandHandler<DispatchDeliveriesCommand, int>
{
    private readonly IMessagingDbContext _db;
    private readonly IPushGateway _pushGateway;
    private readonly IDeviceTokenRegistry _deviceTokenRegistry;

    public DispatchDeliveriesCommandHandler(
        IMessagingDbContext db,
        IPushGateway pushGateway,
        IDeviceTokenRegistry deviceTokenRegistry)
    {
        _db = db;
        _pushGateway = pushGateway;
        _deviceTokenRegistry = deviceTokenRegistry;
    }

    public async Task<Result<int>> HandleAsync(DispatchDeliveriesCommand command, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        // Fetch queued or retryable deliveries, prioritized by Critical -> Default -> Bulk per COM-005
        var deliveries = await _db.Deliveries
            .Include(d => d.Notification)
            .Where(d => d.Status == DeliveryStatus.Queued ||
                       (d.Status == DeliveryStatus.Failed && d.NextAttemptAt <= now))
            .Where(d => !d.Notification.ScheduledAt.HasValue || d.Notification.ScheduledAt <= now)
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
                }
                else
                {
                    delivery.RecordFailure(pushResult.ErrorCode ?? "PUSH_ERROR", pushResult.ErrorDetail, now);
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(processedCount);
    }
}
