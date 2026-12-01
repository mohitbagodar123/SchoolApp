using School.SharedKernel.Outbox;

namespace School.Attendance.Contracts.Events;

public record AttendanceSubmittedEvent(
    Guid TenantId,
    Guid SessionId,
    Guid SectionId,
    DateOnly Date,
    int? Period,
    Guid SubmittedByUserId,
    int TotalStudents,
    int PresentCount,
    int AbsentCount,
    int LateCount,
    int HalfDayCount,
    DateTimeOffset SubmittedAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => SubmittedAt;
}

public record AbsenceRecordedEvent(
    Guid TenantId,
    Guid SessionId,
    Guid SectionId,
    Guid StudentId,
    DateOnly Date,
    int? Period,
    DateTimeOffset RecordedAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => RecordedAt;
}

public record AbsenceCorrectedEvent(
    Guid TenantId,
    Guid SessionId,
    Guid SectionId,
    Guid StudentId,
    DateOnly Date,
    int? Period,
    string OldStatus,
    string NewStatus,
    DateTimeOffset CorrectedAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => CorrectedAt;
}

public record LeaveRequestedEvent(
    Guid TenantId,
    Guid LeaveRequestId,
    Guid StudentId,
    Guid SectionId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Category,
    DateTimeOffset RequestedAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => RequestedAt;
}

public record LeaveDecidedEvent(
    Guid TenantId,
    Guid LeaveRequestId,
    Guid StudentId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Decision,
    Guid DecidedByUserId,
    DateTimeOffset DecidedAt) : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OccurredOn => DecidedAt;
}
