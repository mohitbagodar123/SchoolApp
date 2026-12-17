namespace School.Identity.Contracts;

public record PlatformTenantUserStatsDto(
    Guid TenantId,
    int ActiveUserCount,
    int StaffCount,
    int ActiveUsers30d,
    DateTimeOffset? LastLoginAt);

public record UserDisplayLabelDto(
    Guid UserId,
    string DisplayLabel);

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
    Task<Dictionary<Guid, PlatformTenantUserStatsDto>> GetPlatformTenantUserStatsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new Dictionary<Guid, PlatformTenantUserStatsDto>());
    Task<Dictionary<Guid, UserDisplayLabelDto>> GetUserDisplayLabelsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default)
        => Task.FromResult(new Dictionary<Guid, UserDisplayLabelDto>());
}
