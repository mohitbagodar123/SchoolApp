using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class SchoolPayment : Entity
{
    protected SchoolPayment() { }

    public Guid SchoolId { get; private set; }
    public decimal Amount { get; private set; }
    public string PaymentMode { get; private set; } = "UPI";
    public string PaymentStatus { get; private set; } = "Paid";
    public DateOnly PaidOn { get; private set; }
    public string? PeriodLabel { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? Notes { get; private set; }
    public Guid? RecordedByUserId { get; private set; }

    public static SchoolPayment Create(
        Guid schoolId,
        decimal amount,
        string paymentMode,
        string paymentStatus,
        DateOnly paidOn,
        string? periodLabel = null,
        string? referenceNumber = null,
        string? notes = null,
        Guid? recordedByUserId = null)
    {
        if (schoolId == Guid.Empty)
        {
            throw new ArgumentException("SchoolId is required.", nameof(schoolId));
        }

        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(paymentMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentStatus);

        var now = DateTimeOffset.UtcNow;
        return new SchoolPayment
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            Amount = amount,
            PaymentMode = paymentMode.Trim(),
            PaymentStatus = paymentStatus.Trim(),
            PaidOn = paidOn,
            PeriodLabel = string.IsNullOrWhiteSpace(periodLabel) ? null : periodLabel.Trim(),
            ReferenceNumber = string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            RecordedByUserId = recordedByUserId,
            CreatedAt = now,
            UpdatedAt = now
        };
    }
}
