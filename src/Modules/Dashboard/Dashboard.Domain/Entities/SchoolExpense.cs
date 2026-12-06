using School.SharedKernel.Primitives;

namespace School.Dashboard.Domain.Entities;

public class SchoolExpense : TenantEntity
{
    public static readonly IReadOnlySet<string> AllowedCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Utilities",
        "Maintenance",
        "Supplies",
        "Transport",
        "Events",
        "Rent",
        "Other"
    };

    public static readonly IReadOnlySet<string> AllowedPaymentModes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Cash",
        "UPI",
        "BankTransfer",
        "Cheque"
    };

    protected SchoolExpense() { }

    public string Title { get; private set; } = string.Empty;
    public string Category { get; private set; } = "Other";
    public decimal Amount { get; private set; }
    public DateOnly ExpenseDate { get; private set; }
    public string PaymentMode { get; private set; } = "Cash";
    public string? VendorName { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? Notes { get; private set; }
    public bool IsVoided { get; private set; }
    public DateTimeOffset? VoidedAt { get; private set; }
    public string? VoidReason { get; private set; }

    public static SchoolExpense Create(
        Guid tenantId,
        string title,
        string category,
        decimal amount,
        DateOnly expenseDate,
        string paymentMode,
        string? vendorName,
        string? referenceNumber,
        string? notes,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Expense title is required.", nameof(title));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Expense amount must be positive.");
        }

        var normalizedCategory = AllowedCategories.FirstOrDefault(c => c.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "Other";
        var normalizedMode = AllowedPaymentModes.FirstOrDefault(m => m.Equals(paymentMode.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "Cash";
        var now = DateTimeOffset.UtcNow;

        return new SchoolExpense
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Title = title.Trim(),
            Category = normalizedCategory,
            Amount = decimal.Round(amount, 2),
            ExpenseDate = expenseDate,
            PaymentMode = normalizedMode,
            VendorName = string.IsNullOrWhiteSpace(vendorName) ? null : vendorName.Trim(),
            ReferenceNumber = string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            IsVoided = false,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };
    }

    public void Void(string? reason, Guid voidedBy)
    {
        if (IsVoided) return;
        IsVoided = true;
        VoidedAt = DateTimeOffset.UtcNow;
        VoidReason = string.IsNullOrWhiteSpace(reason) ? "Voided by administrator" : reason.Trim();
        UpdatedAt = VoidedAt.Value;
    }
}
