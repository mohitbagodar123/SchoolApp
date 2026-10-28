using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class School : Entity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Board { get; set; } = "CBSE";
    public string TimeZone { get; set; } = "Asia/Kolkata";
    public List<string> Languages { get; set; } = ["en", "hi"];
    public string Status { get; set; } = "Active"; // Active, Suspended
    public string? SuspensionReason { get; set; }
    public int MaxStudents { get; set; } = 1000;
    public int SmsMonthlyCap { get; set; } = 5000;
    public int SmsUsedThisMonth { get; set; }
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactMobile { get; set; } = string.Empty;

    public bool IsActive => string.Equals(Status, "Active", StringComparison.OrdinalIgnoreCase);

    public void Suspend(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Status = "Suspended";
        SuspensionReason = reason;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reactivate()
    {
        Status = "Active";
        SuspensionReason = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateLimits(int maxStudents, int smsMonthlyCap)
    {
        if (maxStudents <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxStudents), "Max students must be greater than zero.");
        }

        if (smsMonthlyCap < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(smsMonthlyCap), "SMS monthly cap cannot be negative.");
        }

        MaxStudents = maxStudents;
        SmsMonthlyCap = smsMonthlyCap;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
