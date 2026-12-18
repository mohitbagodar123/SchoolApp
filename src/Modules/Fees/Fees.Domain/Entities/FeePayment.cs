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
    public DateTimeOffset? SubmittedAt { get; private set; }
    public Guid? VerifiedByUserId { get; private set; }
    public DateTimeOffset? VerifiedAt { get; private set; }
    public string? RejectionReason { get; private set; }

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

    public void SubmitUtr(string utrNumber, string? notes, DateTimeOffset submittedAt)
    {
        if (Method != PaymentMethod.UpiIntent)
        {
            throw new InvalidOperationException("UTR can only be submitted for UPI intent payments.");
        }

        if (Status != PaymentStatus.Pending)
        {
            throw new InvalidOperationException("UTR can only be submitted for pending UPI payments.");
        }

        var normalizedUtr = utrNumber.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedUtr))
        {
            throw new ArgumentException("UTR number is required.", nameof(utrNumber));
        }

        ProviderTransactionId = normalizedUtr;
        Status = PaymentStatus.PendingVerification;
        SubmittedAt = submittedAt;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = notes.Trim();
        }
        UpdatedAt = submittedAt;
    }

    public void ApproveUpi(
        Guid verifiedByUserId,
        string receiptNumber,
        string verificationHash,
        DateTimeOffset approvedAt)
    {
        if (Status != PaymentStatus.PendingVerification)
        {
            throw new InvalidOperationException("Only payments pending verification can be approved.");
        }

        if (string.IsNullOrWhiteSpace(ProviderTransactionId))
        {
            throw new InvalidOperationException("Cannot approve UPI payment without a submitted UTR.");
        }

        VerifiedByUserId = verifiedByUserId;
        VerifiedAt = approvedAt;
        RejectionReason = null;
        MarkSucceeded(ProviderTransactionId, receiptNumber, verificationHash, approvedAt);
    }

    public void RejectUpi(
        Guid rejectedByUserId,
        string reason,
        DateTimeOffset rejectedAt)
    {
        if (Status != PaymentStatus.PendingVerification)
        {
            throw new InvalidOperationException("Only payments pending verification can be rejected.");
        }

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? "UTR verification failed" : reason.Trim();
        var rejectedUtr = ProviderTransactionId;

        VerifiedByUserId = rejectedByUserId;
        VerifiedAt = rejectedAt;
        RejectionReason = trimmedReason;
        // Clear ProviderTransactionId so the unique index does not block a corrected retry.
        ProviderTransactionId = null;
        Status = PaymentStatus.Failed;
        Notes = string.IsNullOrWhiteSpace(rejectedUtr)
            ? $"Rejected: {trimmedReason}"
            : $"Rejected UTR {rejectedUtr}: {trimmedReason}";
        UpdatedAt = rejectedAt;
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
