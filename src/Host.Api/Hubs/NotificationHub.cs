using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace School.Host.Api.Hubs;

[Authorize]
public sealed class NotificationHub : Hub
{
    public static string UserGroup(Guid tenantId, Guid userId) => $"tenant:{tenantId}:user:{userId}";

    public override async Task OnConnectedAsync()
    {
        var tenantClaim = Context.User?.FindFirst("sid")?.Value
                          ?? Context.User?.FindFirst("tenant_id")?.Value
                          ?? Context.User?.FindFirst("tid")?.Value;
        var userClaim = Context.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                        ?? Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(tenantClaim, out var tenantId) ||
            !Guid.TryParse(userClaim, out var userId) ||
            tenantId == Guid.Empty ||
            userId == Guid.Empty)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(tenantId, userId), Context.ConnectionAborted)
            .ConfigureAwait(false);

        await base.OnConnectedAsync().ConfigureAwait(false);
    }
}
