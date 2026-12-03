using School.Fees.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Fees.Domain.Entities;

/// <summary>
/// Cash counter shift session for daily fee collection reconciliation.
/// </summary>
public class CashCounterSession : TenantEntity
{
    protected CashCounterSession() { }

    public Guid OpenedByUserId { get; private set; }
    public string OpenedByName { get; private set; } = string.Empty;
    public DateTimeOffset OpenedAt { get; private set; }
    public decimal OpeningCashAmount { get; private set; }

    public Guid? ClosedByUserId { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public decimal? DeclaredCashAmount { get; private set; }
    public decimal ExpectedCashAmount { get; private set; }
    public decimal ExpectedUpiAmount { get; private set; }
    public decimal ExpectedCardAmount { get; private set; }
    public decimal ExpectedChequeAmount { get; private set; }
    public decimal ExpectedNetBankingAmount { get; private set; }
    public decimal? VarianceAmount { get; private set; }
    public CounterSessionStatus Status { get; private set; } = CounterSessionStatus.Open;
    public string? Notes { get; private set; }

    public static CashCounterSession Open(
        Guid tenantId,
        Guid openedByUserId,
        string openedByName,
        decimal openingCashAmount,
        string? notes,
        DateTimeOffset openedAt)
    {
        if (openingCashAmount < 0m)
        {
            throw new ArgumentException("Opening cash amount cannot be negative.", nameof(openingCashAmount));
        }

        return new CashCounterSession
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            OpenedByUserId = openedByUserId,
            OpenedByName = string.IsNullOrWhiteSpace(openedByName) ? "Counter Staff" : openedByName.Trim(),
            OpenedAt = openedAt,
            OpeningCashAmount = openingCashAmount,
            Status = CounterSessionStatus.Open,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAt = openedAt,
            UpdatedAt = openedAt,
            CreatedBy = openedByUserId
        };
    }

    public void Close(
        Guid closedByUserId,
        decimal declaredCashAmount,
        decimal expectedCash,
        decimal expectedUpi,
        decimal expectedCard,
        decimal expectedCheque,
        decimal expectedNetBanking,
        string? notes,
        DateTimeOffset closedAt)
    {
        if (Status == CounterSessionStatus.Closed)
        {
            throw new InvalidOperationException("Counter session is already closed.");
        }

        if (declaredCashAmount < 0m)
        {
            throw new ArgumentException("Declared cash amount cannot be negative.", nameof(declaredCashAmount));
        }

        ClosedByUserId = closedByUserId;
        ClosedAt = closedAt;
        DeclaredCashAmount = declaredCashAmount;
        ExpectedCashAmount = expectedCash;
        ExpectedUpiAmount = expectedUpi;
        ExpectedCardAmount = expectedCard;
        ExpectedChequeAmount = expectedCheque;
        ExpectedNetBankingAmount = expectedNetBanking;
        VarianceAmount = declaredCashAmount - (OpeningCashAmount + expectedCash);
        Status = CounterSessionStatus.Closed;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = string.IsNullOrWhiteSpace(Notes) ? notes.Trim() : $"{Notes} | {notes.Trim()}";
        }
        UpdatedAt = closedAt;
    }
}
