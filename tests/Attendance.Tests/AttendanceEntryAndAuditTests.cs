using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Queries;
using School.Attendance.Contracts.Events;
using School.Attendance.Domain.Enums;
using School.Records.Contracts.DTOs;
using Xunit;

namespace School.Attendance.Tests;

public class AttendanceEntryAndAuditTests
{
    [Fact]
    public async Task AdminEdit_WithoutReason_ShouldBeRejectedWithReasonRequired()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var sectionId = Guid.CreateVersion7();
        var student1 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var directory = new TestStudentDirectory { Students = [student1] };

        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, admin, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        var session = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 29)))).Value;
        var entryId = session.Entries[0].Id;

        var handler = new UpdateAttendanceEntryCommandHandler(
            db,
            tenantContext,
            admin,
            new TestSchoolSettingsService(),
            new TestOutboxWriter(),
            NullLogger<UpdateAttendanceEntryCommandHandler>.Instance);

        // Act: Reason is only 3 chars (fails ATT-009)
        var command = new UpdateAttendanceEntryCommand(entryId, "Absent", "Sick", "No");
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("REASON_REQUIRED");
    }

    [Fact]
    public async Task AdminEdit_WithValidReason_ShouldUpdateEntryAndCreateAudit()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var sectionId = Guid.CreateVersion7();
        var student1 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var directory = new TestStudentDirectory { Students = [student1] };

        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, admin, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        var session = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 29)))).Value;
        var entryId = session.Entries[0].Id;

        var handler = new UpdateAttendanceEntryCommandHandler(
            db,
            tenantContext,
            admin,
            new TestSchoolSettingsService(),
            new TestOutboxWriter(),
            NullLogger<UpdateAttendanceEntryCommandHandler>.Instance);

        // Act: Valid reason >= 5 chars per ATT-009
        var command = new UpdateAttendanceEntryCommand(entryId, "Late", "Bus delayed", "School bus broke down on route 4");
        var result = await handler.HandleAsync(command);

        // Assert (ATT-009, ATT-010)
        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Late");

        var audit = db.Audits.FirstOrDefault(a => a.EntryId == entryId);
        audit.Should().NotBeNull();
        audit!.OldStatus.Should().Be("Present");
        audit.NewStatus.Should().Be("Late");
        audit.Reason.Should().Be("School bus broke down on route 4");
        audit.ChangedByRole.Should().Be("SchoolAdmin");
    }

    [Fact]
    public async Task ChangingFromAbsentToPresent_ShouldEnqueueAbsenceCorrectedEvent()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var sectionId = Guid.CreateVersion7();
        var student1 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var directory = new TestStudentDirectory { Students = [student1] };

        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, admin, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        var session = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 29)))).Value;
        var entryId = session.Entries[0].Id;

        var outbox = new TestOutboxWriter();
        var updateHandler = new UpdateAttendanceEntryCommandHandler(
            db,
            tenantContext,
            admin,
            new TestSchoolSettingsService(),
            outbox,
            NullLogger<UpdateAttendanceEntryCommandHandler>.Instance);

        // First set to Absent
        await updateHandler.HandleAsync(new UpdateAttendanceEntryCommand(entryId, "Absent", null, "Parent reported absence"));

        outbox.EnqueuedEvents.Clear();

        // Now correct to Present (ATT-013)
        var correctionCommand = new UpdateAttendanceEntryCommand(entryId, "Present", null, "Student arrived late with parent note");
        var result = await updateHandler.HandleAsync(correctionCommand);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Present");

        var correctedEvents = outbox.EnqueuedEvents
            .Where(e => e.Event is AbsenceCorrectedEvent)
            .Select(e => (AbsenceCorrectedEvent)e.Event)
            .ToList();

        correctedEvents.Should().HaveCount(1);
        correctedEvents[0].OldStatus.Should().Be("Absent");
        correctedEvents[0].NewStatus.Should().Be("Present");
        correctedEvents[0].StudentId.Should().Be(student1.Id);
    }

    [Fact]
    public async Task Teacher_CreateEditRequestAndAdminApprove_ShouldUpdateEntry()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var teacher = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var sectionId = Guid.CreateVersion7();
        var student1 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var directory = new TestStudentDirectory { Students = [student1] };

        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, teacher, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        var session = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 29)))).Value;
        var entryId = session.Entries[0].Id;

        // 1. Teacher creates edit request (ATT-008)
        var createRequestHandler = new CreateAttendanceEditRequestCommandHandler(
            db, tenantContext, teacher, NullLogger<CreateAttendanceEditRequestCommandHandler>.Instance);

        var createReqCmd = new CreateAttendanceEditRequestCommand(
            session.Id,
            entryId,
            student1.Id,
            "Absent",
            "Student had to leave for medical checkup at 10:30 am");

        var reqResult = await createRequestHandler.HandleAsync(createReqCmd);
        reqResult.IsSuccess.Should().BeTrue();
        reqResult.Value.Status.Should().Be("Pending");

        // 2. Admin approves request (ATT-008, ATT-009)
        var decideHandler = new DecideAttendanceEditRequestCommandHandler(
            db,
            tenantContext,
            admin,
            new TestOutboxWriter(),
            NullLogger<DecideAttendanceEditRequestCommandHandler>.Instance);

        var decideCmd = new DecideAttendanceEditRequestCommand(
            reqResult.Value.Id,
            true,
            "Approved by Principal based on doctor appointment slip",
            "Approved by Principal based on doctor appointment slip");

        var decideResult = await decideHandler.HandleAsync(decideCmd);

        // Assert
        decideResult.IsSuccess.Should().BeTrue();
        decideResult.Value.Status.Should().Be("Approved");

        var updatedEntry = db.Entries.First(e => e.Id == entryId);
        updatedEntry.Status.Should().Be(AttendanceStatus.Absent);

        var audit = db.Audits.FirstOrDefault(a => a.EntryId == entryId && a.NewStatus == "Absent");
        audit.Should().NotBeNull();
        audit!.Reason.Should().Contain("Approved by Principal");
    }
}
