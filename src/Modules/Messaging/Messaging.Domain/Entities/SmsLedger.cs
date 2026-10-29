using School.SharedKernel.Primitives;

namespace School.Messaging.Domain.Entities;

public class SmsLedger : TenantEntity
{
    protected SmsLedger() { }

    public string YearMonth { get; private set; } = string.Empty; // e.g. "2026-10"
    public int CreditsCap { get; private set; } = 5000;
    public int CreditsUsed { get; private set; }
    public int ReservedAllowance { get; private set; } = 500;
    public DateTimeOffset? LastWarningAt { get; private set; }

    public int CreditsRemaining => Math.Max(0, CreditsCap - CreditsUsed);
    public double UsagePercentage => CreditsCap == 0 ? 0 : (double)CreditsUsed / CreditsCap * 100.0;
    public bool IsAtOrAbove80Percent => UsagePercentage >= 80.0;

    public static SmsLedger Create(
        Guid tenantId,
        string yearMonth,
        int creditsCap = 5000,
        int reservedAllowance = 500)
    {
        return new SmsLedger
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            YearMonth = yearMonth.Trim(),
            CreditsCap = creditsCap,
            CreditsUsed = 0,
            ReservedAllowance = reservedAllowance,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public bool CanConsume(int count, bool isReservedPriority)
    {
        if (count <= 0) return true;

        if (isReservedPriority)
        {
            // OTP / Critical absence alerts can consume up to the absolute cap
            return (CreditsUsed + count) <= CreditsCap;
        }

        // Bulk circulars and general reminders cannot tap into the reserved allowance
        var nonReservedCap = Math.Max(0, CreditsCap - ReservedAllowance);
        return (CreditsUsed + count) <= nonReservedCap;
    }

    public bool TryConsume(int count, bool isReservedPriority)
    {
        if (!CanConsume(count, isReservedPriority))
        {
            return false;
        }

        CreditsUsed += count;
        UpdatedAt = DateTimeOffset.UtcNow;
        return true;
    }

    public void RecordWarning(DateTimeOffset warningAt)
    {
        LastWarningAt = warningAt;
        UpdatedAt = warningAt;
    }
}
