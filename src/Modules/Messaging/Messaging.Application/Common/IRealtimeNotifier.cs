using School.Messaging.Contracts.DTOs;

namespace School.Messaging.Application.Common;

/// <summary>
/// Port for pushing real-time in-app notifications to connected clients (e.g., SignalR).
/// </summary>
public interface IRealtimeNotifier
{
    Task NotifyUserAsync(
        Guid tenantId,
        Guid userId,
        InboxItemDto item,
        CancellationToken cancellationToken = default);
}
