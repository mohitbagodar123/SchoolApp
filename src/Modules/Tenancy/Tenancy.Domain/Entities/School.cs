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
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactMobile { get; set; } = string.Empty;
    public string PaymentMode { get; set; } = "None";
    public string PaymentStatus { get; set; } = "Pending";
    public string SubscriptionPlan { get; set; } = "Standard";
    public string BillingCycle { get; set; } = "Annual";
    public decimal SubscriptionAmount { get; set; }
    public DateOnly? LastPaymentDate { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string? PaymentReference { get; set; }
    public string? BillingNotes { get; set; }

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

    public void UpdateLimits(int maxStudents)
    {
        if (maxStudents <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxStudents), "Max students must be greater than zero.");
        }

        MaxStudents = maxStudents;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateBilling(
        string paymentMode,
        string paymentStatus,
        string subscriptionPlan,
        string billingCycle,
        decimal subscriptionAmount,
        DateOnly? lastPaymentDate,
        DateOnly? nextDueDate,
        string? paymentReference,
        string? billingNotes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentStatus);
        ArgumentException.ThrowIfNullOrWhiteSpace(subscriptionPlan);
        ArgumentException.ThrowIfNullOrWhiteSpace(billingCycle);

        if (subscriptionAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(subscriptionAmount), "Subscription amount cannot be negative.");
        }

        PaymentMode = paymentMode.Trim();
        PaymentStatus = paymentStatus.Trim();
        SubscriptionPlan = subscriptionPlan.Trim();
        BillingCycle = billingCycle.Trim();
        SubscriptionAmount = subscriptionAmount;
        LastPaymentDate = lastPaymentDate;
        NextDueDate = nextDueDate;
        PaymentReference = string.IsNullOrWhiteSpace(paymentReference) ? null : paymentReference.Trim();
        BillingNotes = string.IsNullOrWhiteSpace(billingNotes) ? null : billingNotes.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
