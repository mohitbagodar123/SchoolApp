namespace School.Identity.Contracts;

/// <summary>
/// Read-only cross-module contract to resolve user contact metadata without exposing Identity entities.
/// </summary>
public interface IUserDirectory
{
    Task<string?> GetUserMobileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetUserIdsByRoleAsync(Guid tenantId, string role, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetActiveUserIdsAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<Guid?> GetUserIdByMobileAsync(Guid tenantId, string mobile, CancellationToken cancellationToken = default)
        => Task.FromResult<Guid?>(null);
}
