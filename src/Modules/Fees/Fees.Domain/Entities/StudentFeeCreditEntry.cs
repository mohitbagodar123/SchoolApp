using School.Fees.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Fees.Domain.Entities;

/// <summary>
/// Append-only ledger entry for student advance fee deposits and invoice applications.
/// </summary>
public class StudentFeeCreditEntry : TenantEntity
{
    protected StudentFeeCreditEntry() { }

    public Guid StudentId { get; private set; }
    public string StudentName { get; private set; } = string.Empty;
    public string AdmissionNumber { get; private set; } = string.Empty;
    public CreditEntryType EntryType { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod Method { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public string? ReferenceNo { get; private set; }
    public Guid? FeeInvoiceId { get; private set; }
    public Guid CollectedByUserId { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    public static StudentFeeCreditEntry RecordDeposit(
        Guid tenantId,
        Guid studentId,
        string studentName,
        string admissionNumber,
        decimal amount,
        PaymentMethod method,
        string receiptNumber,
        string? referenceNo,
        Guid collectedByUserId,
        string? notes,
        DateTimeOffset occurredAt)
    {
        if (amount <= 0m)
        {
            throw new ArgumentException("Advance deposit amount must be positive.", nameof(amount));
        }

        return new StudentFeeCreditEntry
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StudentId = studentId,
            StudentName = studentName.Trim(),
            AdmissionNumber = admissionNumber.Trim(),
            EntryType = CreditEntryType.AdvanceDeposit,
            Amount = amount,
            Method = method,
            ReceiptNumber = receiptNumber.Trim(),
            ReferenceNo = string.IsNullOrWhiteSpace(referenceNo) ? null : referenceNo.Trim(),
            CollectedByUserId = collectedByUserId,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            OccurredAt = occurredAt,
            CreatedAt = occurredAt,
            UpdatedAt = occurredAt,
            CreatedBy = collectedByUserId
        };
    }

    public static StudentFeeCreditEntry RecordApplication(
        Guid tenantId,
        Guid studentId,
        string studentName,
        string admissionNumber,
        decimal appliedAmount,
        Guid feeInvoiceId,
        string receiptNumber,
        Guid appliedByUserId,
        string? notes,
        DateTimeOffset occurredAt)
    {
        if (appliedAmount <= 0m)
        {
            throw new ArgumentException("Applied credit amount must be positive.", nameof(appliedAmount));
        }

        return new StudentFeeCreditEntry
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StudentId = studentId,
            StudentName = studentName.Trim(),
            AdmissionNumber = admissionNumber.Trim(),
            EntryType = CreditEntryType.AppliedToInvoice,
            Amount = -appliedAmount,
            Method = PaymentMethod.AdvanceCredit,
            ReceiptNumber = receiptNumber.Trim(),
            FeeInvoiceId = feeInvoiceId,
            CollectedByUserId = appliedByUserId,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            OccurredAt = occurredAt,
            CreatedAt = occurredAt,
            UpdatedAt = occurredAt,
            CreatedBy = appliedByUserId
        };
    }
}
