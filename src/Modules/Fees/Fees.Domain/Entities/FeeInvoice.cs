using System.Security.Cryptography;
using School.Fees.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Fees.Domain.Entities;

/// <summary>
/// Student fee ledger / invoice for a term (FEE-001 to FEE-004).
/// </summary>
public class FeeInvoice : TenantEntity
{
    private readonly List<FeeInvoiceLineItem> _lineItems = [];
    private readonly List<FeePayment> _payments = [];

    protected FeeInvoice() { }

    public Guid? FeeStructureId { get; private set; }
    public Guid StudentId { get; private set; }
    public string StudentName { get; private set; } = string.Empty;
    public string AdmissionNumber { get; private set; } = string.Empty;
    public string ClassName { get; private set; } = string.Empty;
    public string InvoiceNumber { get; private set; } = string.Empty;
    public string TermName { get; private set; } = string.Empty;
    public DateOnly DueDate { get; private set; }
    public string UpiVpa { get; private set; } = "vidyalaya@upi";
    public decimal SubtotalAmount { get; private set; }
    public decimal ConcessionAmount { get; private set; }
    public decimal LateFeeAmount { get; private set; }
    public decimal NetAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Pending;

    public decimal BalanceAmount => Math.Max(0, NetAmount - PaidAmount);
    public IReadOnlyCollection<FeeInvoiceLineItem> LineItems => _lineItems.AsReadOnly();
    public IReadOnlyCollection<FeePayment> Payments => _payments.AsReadOnly();

    public static FeeInvoice Create(
        Guid tenantId,
        Guid? feeStructureId,
        Guid studentId,
        string studentName,
        string admissionNumber,
        string className,
        string invoiceNumber,
        string termName,
        DateOnly dueDate,
        string upiVpa,
        IEnumerable<(string HeadName, FeeHeadCategory Category, decimal Amount)> items,
        decimal concessionAmount = 0m,
        decimal lateFeeAmount = 0m,
        Guid? createdBy = null)
    {
        if (concessionAmount < 0 || lateFeeAmount < 0)
        {
            throw new ArgumentException("Concession and late fee must be non-negative.");
        }

        var now = DateTimeOffset.UtcNow;
        var invoice = new FeeInvoice
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            FeeStructureId = feeStructureId,
            StudentId = studentId,
            StudentName = studentName.Trim(),
            AdmissionNumber = admissionNumber.Trim(),
            ClassName = className.Trim(),
            InvoiceNumber = invoiceNumber.Trim(),
            TermName = termName.Trim(),
            DueDate = dueDate,
            UpiVpa = string.IsNullOrWhiteSpace(upiVpa) ? "vidyalaya@upi" : upiVpa.Trim(),
            ConcessionAmount = concessionAmount,
            LateFeeAmount = lateFeeAmount,
            PaidAmount = 0m,
            Status = InvoiceStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };

        foreach (var (headName, category, amount) in items)
        {
            if (amount <= 0)
            {
                throw new ArgumentException($"Line item '{headName}' must have positive amount.", nameof(items));
            }
            invoice._lineItems.Add(new FeeInvoiceLineItem(headName.Trim(), category, amount));
        }

        if (invoice._lineItems.Count == 0)
        {
            throw new ArgumentException("Invoice requires at least one fee line item.", nameof(items));
        }

        invoice.SubtotalAmount = invoice._lineItems.Sum(l => l.Amount);
        invoice.NetAmount = Math.Max(0m, invoice.SubtotalAmount - concessionAmount + lateFeeAmount);
        if (invoice.NetAmount == 0m)
        {
            invoice.Status = InvoiceStatus.Paid;
        }

        return invoice;
    }

    public FeePayment CreatePendingUpiPayment(
        decimal amount,
        string merchantTransactionRef,
        string upiIntentUri,
        Guid initiatedByUserId)
    {
        if (amount <= 0 || amount > BalanceAmount)
        {
            throw new ArgumentException("Payment amount must be positive and cannot exceed remaining balance.", nameof(amount));
        }

        var payment = FeePayment.CreatePending(
            TenantId,
            Id,
            StudentId,
            amount,
            PaymentMethod.UpiIntent,
            merchantTransactionRef,
            upiIntentUri,
            initiatedByUserId);

        _payments.Add(payment);
        UpdatedAt = DateTimeOffset.UtcNow;
        return payment;
    }

    public FeePayment RecordOfflinePayment(
        decimal amount,
        PaymentMethod method,
        string receiptNumber,
        string verificationHash,
        Guid collectedByUserId,
        string? referenceNo,
        string? notes,
        DateTimeOffset paidAt)
    {
        if (amount <= 0 || amount > BalanceAmount)
        {
            throw new ArgumentException("Payment amount must be positive and cannot exceed remaining balance.", nameof(amount));
        }

        var merchantRef = $"OFFLINE-{RandomNumberGenerator.GetHexString(16)}";
        var payment = FeePayment.CreateSucceededOffline(
            TenantId,
            Id,
            StudentId,
            amount,
            method,
            merchantRef,
            referenceNo ?? merchantRef,
            receiptNumber,
            verificationHash,
            collectedByUserId,
            notes,
            paidAt);

        _payments.Add(payment);
        RecomputeTotals(paidAt);
        return payment;
    }

    public void ReconcileSucceededPayment(DateTimeOffset at)
    {
        RecomputeTotals(at);
    }

    /// <summary>
    /// Updates the accrued late fee on an unpaid/partially paid invoice and recalculates net/status.
    /// </summary>
    public bool ApplyLateFee(decimal newLateFeeAmount, DateTimeOffset at)
    {
        if (newLateFeeAmount < 0m)
        {
            throw new ArgumentException("Late fee amount cannot be negative.", nameof(newLateFeeAmount));
        }

        if (Status is InvoiceStatus.Paid or InvoiceStatus.Waived || newLateFeeAmount <= LateFeeAmount)
        {
            return false;
        }

        LateFeeAmount = newLateFeeAmount;
        NetAmount = Math.Max(0m, SubtotalAmount - ConcessionAmount + LateFeeAmount);
        RecomputeTotals(at);
        if (PaidAmount == 0m && NetAmount > 0m)
        {
            Status = InvoiceStatus.Overdue;
        }

        return true;
    }

    private void RecomputeTotals(DateTimeOffset at)
    {
        PaidAmount = _payments
            .Where(p => p.Status == PaymentStatus.Succeeded)
            .Sum(p => p.Amount);

        if (PaidAmount >= NetAmount)
        {
            Status = InvoiceStatus.Paid;
        }
        else if (PaidAmount > 0m)
        {
            Status = InvoiceStatus.Partial;
        }
        else
        {
            Status = InvoiceStatus.Pending;
        }

        UpdatedAt = at;
    }
}

public class FeeInvoiceLineItem
{
    protected FeeInvoiceLineItem() { }

    public FeeInvoiceLineItem(string headName, FeeHeadCategory category, decimal amount)
    {
        HeadName = headName;
        Category = category;
        Amount = amount;
    }

    public string HeadName { get; private set; } = string.Empty;
    public FeeHeadCategory Category { get; private set; }
    public decimal Amount { get; private set; }
}
