using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Queries;
using School.Attendance.Contracts.Events;
using School.Attendance.Domain.Enums;
using School.Records.Contracts.DTOs;
using Xunit;

namespace School.Attendance.Tests;

public class LeaveRequestTests
{
    [Fact]
    public async Task SubmitAndApproveLeaveRequest_ShouldPersistAndEmitOutboxEvents()
    {
        // Arrange (LV-001, LV-002)
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var parentUser = new TestCurrentUser { TenantId = tenantId, Role = "Parent" };
        var teacherUser = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var outbox = new TestOutboxWriter();

        var studentId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();

        var submitHandler = new SubmitLeaveRequestCommandHandler(
            db, tenantContext, parentUser, outbox, NullLogger<SubmitLeaveRequestCommandHandler>.Instance);

        var submitResult = await submitHandler.HandleAsync(new SubmitLeaveRequestCommand(
            studentId,
            sectionId,
            new DateOnly(2026, 11, 10),
            new DateOnly(2026, 11, 11),
            "FamilyEvent",
            "Attending sister wedding out of town."));

        submitResult.IsSuccess.Should().BeTrue();
        submitResult.Value.Status.Should().Be("Pending");
        outbox.EnqueuedEvents.Should().ContainSingle(e => e.Event is LeaveRequestedEvent);

        // Act: Teacher approves leave
        var decideHandler = new DecideLeaveRequestCommandHandler(
            db, tenantContext, teacherUser, outbox, NullLogger<DecideLeaveRequestCommandHandler>.Instance);

        var decideResult = await decideHandler.HandleAsync(new DecideLeaveRequestCommand(
            submitResult.Value.Id,
            IsApproved: true,
            DecisionNotes: "Approved by class teacher."));

        // Assert
        decideResult.IsSuccess.Should().BeTrue();
        decideResult.Value.Status.Should().Be("Approved");
        outbox.EnqueuedEvents.Should().ContainSingle(e => e.Event is LeaveDecidedEvent);

        var listHandler = new GetLeaveRequestsQueryHandler(db, tenantContext);
        var listResult = await listHandler.HandleAsync(new GetLeaveRequestsQuery(studentId, sectionId, "Approved"));
        listResult.IsSuccess.Should().BeTrue();
        listResult.Value.Should().ContainSingle();
    }

    [Fact]
    public async Task AttendanceWithApprovedLeave_ShouldPrePopulateLeaveAndSuppressAbsenceAlert()
    {
        // Arrange (LV-003)
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var teacherUser = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var outbox = new TestOutboxWriter();
        var settings = new TestSchoolSettingsService { CutOffTime = TimeSpan.Zero };

        var sectionId = Guid.CreateVersion7();
        var leaveStudent = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var absentStudent = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-2", "Diya", "Patel", "Diya Patel", Guid.NewGuid(), sectionId, "2", null, true);
        var directory = new TestStudentDirectory { Students = [leaveStudent, absentStudent] };

        var targetDate = new DateOnly(2026, 11, 12);

        // Seed approved leave for leaveStudent
        var submitHandler = new SubmitLeaveRequestCommandHandler(
            db, tenantContext, teacherUser, outbox, NullLogger<SubmitLeaveRequestCommandHandler>.Instance);
        var leaveCreated = await submitHandler.HandleAsync(new SubmitLeaveRequestCommand(
            leaveStudent.Id, sectionId, targetDate, targetDate, "Medical", "Fever recovery"));
        var decideHandler = new DecideLeaveRequestCommandHandler(
            db, tenantContext, teacherUser, outbox, NullLogger<DecideLeaveRequestCommandHandler>.Instance);
        await decideHandler.HandleAsync(new DecideLeaveRequestCommand(leaveCreated.Value.Id, true, "Rest well"));
        outbox.EnqueuedEvents.Clear();

        // Act 1: Open session -> leaveStudent must default to Excused
        var getSession = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, teacherUser, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        var sessionRes = await getSession.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, targetDate));

        sessionRes.IsSuccess.Should().BeTrue();
        sessionRes.Value.Entries.Single(e => e.StudentId == leaveStudent.Id).Status.Should().Be("Excused");
        sessionRes.Value.Entries.Single(e => e.StudentId == absentStudent.Id).Status.Should().Be("Present");

        // Act 2: Submit session marking BOTH as Absent (teacher tries marking absent)
        var submitSession = new SubmitAttendanceSessionCommandHandler(
            db, tenantContext, teacherUser, settings, outbox, NullLogger<SubmitAttendanceSessionCommandHandler>.Instance);
        var submitted = await submitSession.HandleAsync(new SubmitAttendanceSessionCommand(
            sessionRes.Value.Id,
            [
                new SubmitAttendanceEntryItemDto(leaveStudent.Id, nameof(AttendanceStatus.Absent), null, DateTimeOffset.UtcNow),
                new SubmitAttendanceEntryItemDto(absentStudent.Id, nameof(AttendanceStatus.Absent), "Absent without notice", DateTimeOffset.UtcNow),
            ]));

        // Assert (LV-003): leaveStudent stays Excused, NO AbsenceRecordedEvent for leaveStudent, only 1 for absentStudent
        submitted.IsSuccess.Should().BeTrue();
        submitted.Value.Entries.Single(e => e.StudentId == leaveStudent.Id).Status.Should().Be("Excused");
        submitted.Value.Entries.Single(e => e.StudentId == absentStudent.Id).Status.Should().Be("Absent");

        var absenceEvents = outbox.EnqueuedEvents
            .Where(e => e.Event is AbsenceRecordedEvent)
            .Select(e => (AbsenceRecordedEvent)e.Event)
            .ToList();

        absenceEvents.Should().ContainSingle();
        absenceEvents[0].StudentId.Should().Be(absentStudent.Id);
    }
}
