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
        return await ExecuteWithTenantAsync(tenantId, async () =>
            await _db.DeviceTokens
                .AsNoTracking()
                .Where(t => t.TenantId == tenantId && t.UserId == userId && t.IsActive)
                .OrderByDescending(t => t.LastSeenAt)
                .Select(t => t.Token)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> GetActiveDeviceTokensAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await ExecuteWithTenantAsync(tenantId, async () =>
            await _db.DeviceTokens
                .AsNoTracking()
                .Where(t => t.TenantId == tenantId && t.UserId == userId && t.IsActive)
                .OrderByDescending(t => t.LastSeenAt)
                .Select(t => t.Token)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task InvalidateDeviceTokenAsync(Guid tenantId, string deviceToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(deviceToken))
        {
            return;
        }

        await ExecuteWithTenantAsync(tenantId, async () =>
        {
            var trimmed = deviceToken.Trim();
            var tokens = await _db.DeviceTokens
                .Where(t => t.TenantId == tenantId && t.Token == trimmed && t.IsActive)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (tokens.Count == 0)
            {
                return 0;
            }

            foreach (var token in tokens)
            {
                token.Deactivate();
            }

            return await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task RegisterDeviceTokenAsync(Guid tenantId, Guid userId, string deviceToken, string platform, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(platform);

        await ExecuteWithTenantAsync(tenantId, async () =>
        {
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

            return await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<T> ExecuteWithTenantAsync<T>(Guid tenantId, Func<Task<T>> action, CancellationToken cancellationToken)
    {
        if (_db is DbContext dbContext && dbContext.Database.IsRelational())
        {
            await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await dbContext.Database.ExecuteSqlRawAsync(
                "SELECT set_config('app.tenant_id', {0}, true)",
                [tenantId.ToString()],
                cancellationToken).ConfigureAwait(false);

            var result = await action().ConfigureAwait(false);
            await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }

        return await action().ConfigureAwait(false);
    }
}
