using School.SharedKernel.Outbox;

namespace School.Fees.Contracts.Events;

public record FeePaymentSucceededEvent(
    Guid TenantId,
    Guid PaymentId,
    Guid InvoiceId,
    Guid StudentId,
    decimal Amount,
    string ReceiptNumber,
    string VerificationHash,
    DateTimeOffset PaidAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => PaidAt;
}

public record FeeDueReminderEvent(
    Guid TenantId,
    Guid InvoiceId,
    Guid StudentId,
    string StudentName,
    string TermName,
    decimal BalanceAmount,
    DateOnly DueDate,
    DateTimeOffset TriggeredAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => TriggeredAt;
}
