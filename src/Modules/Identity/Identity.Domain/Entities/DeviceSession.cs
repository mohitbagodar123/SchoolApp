using School.SharedKernel.Primitives;

namespace School.Identity.Domain.Entities;

public class DeviceSession : Entity
{
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty; // Android, Windows, Web
    public string RefreshTokenHash { get; set; } = string.Empty;
    public Guid FamilyId { get; set; } = Guid.CreateVersion7();
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RotatedAt { get; set; }
    public string? PreviousRefreshTokenHash { get; set; }
    public bool IsRevoked { get; set; }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;

    public bool IsEligibleForGraceRetry(string presentedHash, DateTimeOffset now, TimeSpan gracePeriod)
    {
        return !IsRevoked &&
               PreviousRefreshTokenHash == presentedHash &&
               RotatedAt.HasValue &&
               now - RotatedAt.Value <= gracePeriod;
    }

    public void Rotate(string newRefreshTokenHash, DateTimeOffset newExpiresAt, DateTimeOffset now)
    {
        PreviousRefreshTokenHash = RefreshTokenHash;
        RefreshTokenHash = newRefreshTokenHash;
        ExpiresAt = newExpiresAt;
        RotatedAt = now;
        UpdatedAt = now;
    }

    public void Revoke()
    {
        IsRevoked = true;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
