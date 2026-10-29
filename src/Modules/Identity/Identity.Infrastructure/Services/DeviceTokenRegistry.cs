using System.Collections.Concurrent;
using School.Identity.Contracts;

namespace School.Identity.Infrastructure.Services;

public class DeviceTokenRegistry : IDeviceTokenRegistry
{
    // (TenantId, UserId) -> DeviceToken
    private static readonly ConcurrentDictionary<(Guid TenantId, Guid UserId), string> UserTokens = new();

    public Task<string?> GetActiveDeviceTokenAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        UserTokens.TryGetValue((tenantId, userId), out var token);
        return Task.FromResult(token);
    }

    public Task InvalidateDeviceTokenAsync(Guid tenantId, string deviceToken, CancellationToken cancellationToken = default)
    {
        var keysToRemove = UserTokens.Where(kvp => kvp.Key.TenantId == tenantId && kvp.Value == deviceToken)
                                     .Select(kvp => kvp.Key)
                                     .ToList();

        foreach (var key in keysToRemove)
        {
            UserTokens.TryRemove(key, out _);
        }

        return Task.CompletedTask;
    }

    public Task RegisterDeviceTokenAsync(Guid tenantId, Guid userId, string deviceToken, string platform, CancellationToken cancellationToken = default)
    {
        UserTokens[(tenantId, userId)] = deviceToken.Trim();
        return Task.CompletedTask;
    }
}
