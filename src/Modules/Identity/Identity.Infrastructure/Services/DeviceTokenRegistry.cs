using Microsoft.EntityFrameworkCore;
using School.Identity.Application.Common;
using School.Identity.Contracts;
using School.Identity.Domain.Entities;

namespace School.Identity.Infrastructure.Services;

public class DeviceTokenRegistry : IDeviceTokenRegistry
{
    private readonly IIdentityDbContext _db;

    public DeviceTokenRegistry(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<string?> GetActiveDeviceTokenAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _db.DeviceTokens
            .AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.UserId == userId && t.IsActive)
            .OrderByDescending(t => t.LastSeenAt)
            .Select(t => t.Token)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> GetActiveDeviceTokensAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _db.DeviceTokens
            .AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.UserId == userId && t.IsActive)
            .OrderByDescending(t => t.LastSeenAt)
            .Select(t => t.Token)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task InvalidateDeviceTokenAsync(Guid tenantId, string deviceToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(deviceToken))
        {
            return;
        }

        var trimmed = deviceToken.Trim();
        var tokens = await _db.DeviceTokens
            .Where(t => t.TenantId == tenantId && t.Token == trimmed && t.IsActive)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (tokens.Count == 0)
        {
            return;
        }

        foreach (var token in tokens)
        {
            token.Deactivate();
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task RegisterDeviceTokenAsync(Guid tenantId, Guid userId, string deviceToken, string platform, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(platform);

        var trimmed = deviceToken.Trim();
        var existing = await _db.DeviceTokens
            .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.UserId == userId && t.Token == trimmed, cancellationToken)
            .ConfigureAwait(false);

        if (existing != null)
        {
            existing.Refresh(platform);
        }
        else
        {
            var entity = DeviceToken.Create(tenantId, userId, trimmed, platform);
            await _db.DeviceTokens.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
