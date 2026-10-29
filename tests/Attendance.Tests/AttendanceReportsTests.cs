using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Queries;
using School.Attendance.Domain.Enums;
using School.Records.Contracts.DTOs;
using Xunit;

namespace School.Attendance.Tests;

public class AttendanceReportsTests
{
    [Fact]
    public async Task DefaultersReport_ShouldIdentifyStudentsBelowThreshold()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var sectionId = Guid.CreateVersion7();

        // 2 students: Aarav will have 100% attendance, Diya will have 50% attendance
        var aarav = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var diya = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-2", "Diya", "Patel", "Diya Patel", Guid.NewGuid(), sectionId, "2", null, true);
        var directory = new TestStudentDirectory { Students = [aarav, diya] };

        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, admin, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);

        var submitHandler = new SubmitAttendanceSessionCommandHandler(
            db, tenantContext, admin, new TestSchoolSettingsService { CutOffTime = TimeSpan.FromHours(23.9) },
            new TestOutboxWriter(), NullLogger<SubmitAttendanceSessionCommandHandler>.Instance);

        // Day 1
        var s1 = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 27)))).Value;
        await submitHandler.HandleAsync(new SubmitAttendanceSessionCommand(s1.Id, [
            new SubmitAttendanceEntryItemDto(aarav.Id, "Present", null, null),
            new SubmitAttendanceEntryItemDto(diya.Id, "Present", null, null)
        ]));

        // Day 2
        var s2 = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 28)))).Value;
        await submitHandler.HandleAsync(new SubmitAttendanceSessionCommand(s2.Id, [
            new SubmitAttendanceEntryItemDto(aarav.Id, "Present", null, null),
            new SubmitAttendanceEntryItemDto(diya.Id, "Absent", null, null)
        ]));

        // Act (ATT-015: threshold 75%)
        var defaulterHandler = new GetDefaultersReportQueryHandler(db, tenantContext, directory);
        var result = await defaulterHandler.HandleAsync(new GetDefaultersReportQuery(sectionId, 75.0));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value[0].StudentId.Should().Be(diya.Id);
        result.Value[0].AttendancePercentage.Should().Be(50.0);
    }

    [Fact]
    public async Task StudentAttendanceHistory_ShouldCalculateHalfDaysAndPercentage()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var sectionId = Guid.CreateVersion7();
        var student = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var directory = new TestStudentDirectory { Students = [student] };

        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, admin, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);

        var submitHandler = new SubmitAttendanceSessionCommandHandler(
            db, tenantContext, admin, new TestSchoolSettingsService { CutOffTime = TimeSpan.FromHours(23.9) },
            new TestOutboxWriter(), NullLogger<SubmitAttendanceSessionCommandHandler>.Instance);

        // Day 1: Present (1.0)
        var s1 = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 26)))).Value;
        await submitHandler.HandleAsync(new SubmitAttendanceSessionCommand(s1.Id, [new SubmitAttendanceEntryItemDto(student.Id, "Present", null, null)]));

        // Day 2: HalfDay (0.5)
        var s2 = (await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 27)))).Value;
        await submitHandler.HandleAsync(new SubmitAttendanceSessionCommand(s2.Id, [new SubmitAttendanceEntryItemDto(student.Id, "HalfDay", null, null)]));

        // Act (ATT-016)
        var historyHandler = new GetStudentAttendanceHistoryQueryHandler(db, tenantContext);
        var result = await historyHandler.HandleAsync(new GetStudentAttendanceHistoryQuery(student.Id));

        // Assert: 1.5 out of 2 = 75.0%
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalSessions.Should().Be(2);
        result.Value.PresentCount.Should().Be(1);
        result.Value.HalfDayCount.Should().Be(1);
        result.Value.AttendancePercentage.Should().Be(75.0);
        result.Value.RecentHistory.Should().HaveCount(2);
    }

    [Fact]
    public async Task MissingAttendanceReport_ShouldFlagUnsubmittedSections()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var sectionId = Guid.CreateVersion7();
        var date = new DateOnly(2026, 10, 29);
        var directory = new TestStudentDirectory();

        // Create a session in draft status (not submitted)
        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, admin, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, date));

        // Act (ATT-014)
        var missingHandler = new GetMissingAttendanceReportQueryHandler(db, tenantContext);
        var result = await missingHandler.HandleAsync(new GetMissingAttendanceReportQuery(date));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value[0].SectionId.Should().Be(sectionId);
    }
}
