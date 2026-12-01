using School.Fees.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Fees.Domain.Entities;

/// <summary>
/// Individual payment transaction (UPI intent or counter Cash/Cheque) against a student fee invoice (FEE-002, FEE-003).
/// </summary>
public class FeePayment : TenantEntity
{
    protected FeePayment() { }

    public Guid FeeInvoiceId { get; private set; }
    public Guid StudentId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod Method { get; private set; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public string MerchantTransactionRef { get; private set; } = string.Empty;
    public string? ProviderTransactionId { get; private set; }
    public string? UpiIntentUri { get; private set; }
    public string? ReceiptNumber { get; private set; }
    public string? VerificationHash { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }
    public Guid? CollectedByUserId { get; private set; }
    public string? Notes { get; private set; }

    internal static FeePayment CreatePending(
        Guid tenantId,
        Guid feeInvoiceId,
        Guid studentId,
        decimal amount,
        PaymentMethod method,
        string merchantTransactionRef,
        string upiIntentUri,
        Guid initiatedByUserId)
    {
        var now = DateTimeOffset.UtcNow;
        return new FeePayment
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            FeeInvoiceId = feeInvoiceId,
            StudentId = studentId,
            Amount = amount,
            Method = method,
            Status = PaymentStatus.Pending,
            MerchantTransactionRef = merchantTransactionRef.Trim(),
            UpiIntentUri = upiIntentUri,
            CollectedByUserId = initiatedByUserId,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = initiatedByUserId
        };
    }

    internal static FeePayment CreateSucceededOffline(
        Guid tenantId,
        Guid feeInvoiceId,
        Guid studentId,
        decimal amount,
        PaymentMethod method,
        string merchantTransactionRef,
        string providerTransactionId,
        string receiptNumber,
        string verificationHash,
        Guid collectedByUserId,
        string? notes,
        DateTimeOffset paidAt)
    {
        return new FeePayment
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            FeeInvoiceId = feeInvoiceId,
            StudentId = studentId,
            Amount = amount,
            Method = method,
            Status = PaymentStatus.Succeeded,
            MerchantTransactionRef = merchantTransactionRef,
            ProviderTransactionId = providerTransactionId,
            ReceiptNumber = receiptNumber,
            VerificationHash = verificationHash,
            PaidAt = paidAt,
            CollectedByUserId = collectedByUserId,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAt = paidAt,
            UpdatedAt = paidAt,
            CreatedBy = collectedByUserId
        };
    }

    public void MarkSucceeded(
        string providerTransactionId,
        string receiptNumber,
        string verificationHash,
        DateTimeOffset paidAt)
    {
        if (Status == PaymentStatus.Succeeded)
        {
            return;
        }

        Status = PaymentStatus.Succeeded;
        ProviderTransactionId = providerTransactionId.Trim();
        ReceiptNumber = receiptNumber.Trim();
        VerificationHash = verificationHash.Trim();
        PaidAt = paidAt;
        UpdatedAt = paidAt;
    }

    public void MarkFailed(string? reason, DateTimeOffset at)
    {
        if (Status == PaymentStatus.Succeeded)
        {
            throw new InvalidOperationException("Cannot mark a succeeded payment as failed.");
        }

        Status = PaymentStatus.Failed;
        Notes = string.IsNullOrWhiteSpace(reason) ? "Payment failed" : reason.Trim();
        UpdatedAt = at;
    }
}
