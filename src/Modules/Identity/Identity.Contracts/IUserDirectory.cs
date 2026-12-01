namespace School.Identity.Contracts;

/// <summary>
/// Read-only cross-module contract to resolve user contact metadata without exposing Identity entities.
/// </summary>
public interface IUserDirectory
{
    Task<string?> GetUserMobileAsync(Guid userId, CancellationToken cancellationToken = default);
}
