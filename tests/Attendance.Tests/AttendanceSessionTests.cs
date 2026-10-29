using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Queries;
using School.Attendance.Contracts.Events;
using School.Attendance.Domain.Enums;
using School.Records.Contracts.DTOs;
using Xunit;

namespace School.Attendance.Tests;

public class AttendanceSessionTests
{
    [Fact]
    public async Task GetOrCreateSession_WhenNotExists_ShouldPopulateRosterDefaultingToPresent()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var user = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var sectionId = Guid.CreateVersion7();
        var student1 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var student2 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-2", "Diya", "Patel", "Diya Patel", Guid.NewGuid(), sectionId, "2", null, true);
        var directory = new TestStudentDirectory { Students = [student1, student2] };

        var handler = new GetOrCreateAttendanceSessionQueryHandler(
            db,
            tenantContext,
            user,
            directory,
            NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);

        var query = new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 29), null);

        // Act
        var result = await handler.HandleAsync(query);

        // Assert (ATT-001, ATT-002)
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.SectionId.Should().Be(sectionId);
        result.Value.Status.Should().Be("Draft");
        result.Value.Entries.Should().HaveCount(2);
        result.Value.Entries.Should().OnlyContain(e => e.Status == "Present");
    }

    [Fact]
    public async Task GetOrCreateSession_WhenSessionAlreadyExists_ShouldReturnExistingWithoutDuplicate()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var user = new TestCurrentUser { TenantId = tenantId };
        var sectionId = Guid.CreateVersion7();
        var date = new DateOnly(2026, 10, 29);
        var directory = new TestStudentDirectory();

        var handler = new GetOrCreateAttendanceSessionQueryHandler(
            db,
            tenantContext,
            user,
            directory,
            NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);

        var query = new GetOrCreateAttendanceSessionQuery(sectionId, date, null);

        // First call creates
        var firstResult = await handler.HandleAsync(query);
        firstResult.IsSuccess.Should().BeTrue();

        // Second call for same key (ATT-001)
        var secondResult = await handler.HandleAsync(query);

        // Assert
        secondResult.IsSuccess.Should().BeTrue();
        secondResult.Value.Id.Should().Be(firstResult.Value.Id);
        db.Sessions.Count().Should().Be(1);
    }

    [Fact]
    public async Task SubmitAttendanceSession_WithinCutoff_ShouldMarkEntriesAndEnqueueAbsenceEvents()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var user = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var sectionId = Guid.CreateVersion7();
        var student1 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var student2 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-2", "Diya", "Patel", "Diya Patel", Guid.NewGuid(), sectionId, "2", null, true);
        var directory = new TestStudentDirectory { Students = [student1, student2] };

        // Create session
        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, user, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        var session = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 29)))).Value;

        // Cutoff set to 23:59 (so current time is within cutoff)
        var settingsService = new TestSchoolSettingsService { CutOffTime = TimeSpan.FromHours(23.9) };
        var outbox = new TestOutboxWriter();

        var submitHandler = new SubmitAttendanceSessionCommandHandler(
            db,
            tenantContext,
            user,
            settingsService,
            outbox,
            NullLogger<SubmitAttendanceSessionCommandHandler>.Instance);

        var submitCommand = new SubmitAttendanceSessionCommand(
            session.Id,
            [
                new SubmitAttendanceEntryItemDto(student1.Id, "Present", null, null),
                new SubmitAttendanceEntryItemDto(student2.Id, "Absent", "Fever", null)
            ]);

        // Act
        var result = await submitHandler.HandleAsync(submitCommand);

        // Assert (ATT-002, ATT-011)
        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Submitted");

        // Verify entries
        var entries = db.Entries.Where(e => e.SessionId == session.Id).ToList();
        entries.First(e => e.StudentId == student1.Id).Status.Should().Be(AttendanceStatus.Present);
        entries.First(e => e.StudentId == student2.Id).Status.Should().Be(AttendanceStatus.Absent);

        // Verify outbox absence event (ATT-011)
        var absenceEvents = outbox.EnqueuedEvents
            .Where(e => e.Event is AbsenceRecordedEvent)
            .Select(e => (AbsenceRecordedEvent)e.Event)
            .ToList();

        absenceEvents.Should().HaveCount(1);
        absenceEvents[0].StudentId.Should().Be(student2.Id);
        absenceEvents[0].TenantId.Should().Be(tenantId);

        // Verify attendance submitted event
        var submittedEvents = outbox.EnqueuedEvents
            .Where(e => e.Event is AttendanceSubmittedEvent)
            .Select(e => (AttendanceSubmittedEvent)e.Event)
            .ToList();
        submittedEvents.Should().HaveCount(1);
        submittedEvents[0].AbsentCount.Should().Be(1);
        submittedEvents[0].PresentCount.Should().Be(1);
    }

    [Fact]
    public async Task SubmitAttendanceSession_AfterCutoff_AsTeacher_ShouldBeRejectedWithCutoffPassed()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var teacher = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var sectionId = Guid.CreateVersion7();
        var student1 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var directory = new TestStudentDirectory { Students = [student1] };

        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, teacher, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        var session = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 29)))).Value;

        // Cut-off set to 00:01 (already passed)
        var settingsService = new TestSchoolSettingsService { CutOffTime = TimeSpan.FromMinutes(1) };
        var outbox = new TestOutboxWriter();

        var submitHandler = new SubmitAttendanceSessionCommandHandler(
            db,
            tenantContext,
            teacher,
            settingsService,
            outbox,
            NullLogger<SubmitAttendanceSessionCommandHandler>.Instance);

        var submitCommand = new SubmitAttendanceSessionCommand(
            session.Id,
            [new SubmitAttendanceEntryItemDto(student1.Id, "Present", null, null)]);

        // Act
        var result = await submitHandler.HandleAsync(submitCommand);

        // Assert (ATT-008)
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ATTENDANCE_CUTOFF_PASSED");
    }

    [Fact]
    public async Task SubmitAttendanceSession_AfterCutoff_AsAdmin_ShouldSucceed()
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

        // Cutoff passed for teachers, but caller is SchoolAdmin
        var settingsService = new TestSchoolSettingsService { CutOffTime = TimeSpan.FromMinutes(1) };
        var outbox = new TestOutboxWriter();

        var submitHandler = new SubmitAttendanceSessionCommandHandler(
            db,
            tenantContext,
            admin,
            settingsService,
            outbox,
            NullLogger<SubmitAttendanceSessionCommandHandler>.Instance);

        var submitCommand = new SubmitAttendanceSessionCommand(
            session.Id,
            [new SubmitAttendanceEntryItemDto(student1.Id, "Present", null, null)]);

        // Act
        var result = await submitHandler.HandleAsync(submitCommand);

        // Assert (ATT-009)
        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be("Submitted");
    }
}
