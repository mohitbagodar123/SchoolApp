using School.SharedKernel.Primitives;

namespace School.Identity.Domain.Entities;

/// <summary>
/// Persisted push notification token for a user's device within a school tenant.
/// </summary>
public class DeviceToken : TenantEntity
{
    protected DeviceToken() { }

    public Guid UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public string Platform { get; private set; } = string.Empty; // android, windows, web
    public string DeviceName { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset LastSeenAt { get; private set; } = DateTimeOffset.UtcNow;

    public static DeviceToken Create(
        Guid tenantId,
        Guid userId,
        string token,
        string platform,
        string? deviceName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentException.ThrowIfNullOrWhiteSpace(platform);

        var now = DateTimeOffset.UtcNow;
        return new DeviceToken
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            UserId = userId,
            Token = token.Trim(),
            Platform = platform.Trim().ToLowerInvariant(),
            DeviceName = string.IsNullOrWhiteSpace(deviceName) ? platform.Trim() : deviceName.Trim(),
            IsActive = true,
            LastSeenAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Refresh(string platform, string? deviceName = null)
    {
        Platform = string.IsNullOrWhiteSpace(platform) ? Platform : platform.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(deviceName))
        {
            DeviceName = deviceName.Trim();
        }
        IsActive = true;
        LastSeenAt = DateTimeOffset.UtcNow;
        UpdatedAt = LastSeenAt;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
