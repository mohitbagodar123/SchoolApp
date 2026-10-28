using School.SharedKernel.Primitives;

namespace School.Identity.Domain.Entities;

public class User : Entity
{
    public string Mobile { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PasswordHash { get; set; }
    public bool IsSuperAdmin { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public int PermissionVersion { get; set; } = 1;

    public bool IsLockedOut(DateTimeOffset now) => LockoutEnd.HasValue && LockoutEnd.Value > now;

    public void RecordFailedLogin(DateTimeOffset now, int maxAttempts = 5)
    {
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= maxAttempts)
        {
            // Exponential or 15-minute standard lockout per AUTH-004
            LockoutEnd = now.AddMinutes(15);
        }
        UpdatedAt = now;
    }

    public void ResetFailedLogins()
    {
        FailedLoginAttempts = 0;
        LockoutEnd = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void BumpPermissionVersion()
    {
        PermissionVersion++;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
