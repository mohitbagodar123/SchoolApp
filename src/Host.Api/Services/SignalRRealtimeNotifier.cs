using Microsoft.AspNetCore.SignalR;
using School.Host.Api.Hubs;
using School.Messaging.Application.Common;
using School.Messaging.Contracts.DTOs;

namespace School.Host.Api.Services;

public sealed class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRRealtimeNotifier(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyUserAsync(
        Guid tenantId,
        Guid userId,
        InboxItemDto item,
        CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients
            .Group(NotificationHub.UserGroup(tenantId, userId))
            .SendAsync("ReceiveNotification", item, cancellationToken);
    }
}
