using School.SharedKernel.Outbox;

namespace School.Academics.Contracts.Events;

public record MarksPublishedEvent(
    Guid TenantId,
    Guid ExamId,
    Guid SectionId,
    Guid PublishedByUserId,
    DateTimeOffset PublishedAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => PublishedAt;
}

public record ReportCardGeneratedEvent(
    Guid TenantId,
    Guid ReportCardId,
    Guid StudentId,
    string PdfBlobKey,
    DateTimeOffset GeneratedAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => GeneratedAt;
}

public record MarkSheetReopenedEvent(
    Guid TenantId,
    Guid MarkSheetId,
    string Reason,
    Guid ReopenedByUserId,
    DateTimeOffset ReopenedAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => ReopenedAt;
}
