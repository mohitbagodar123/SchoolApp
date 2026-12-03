using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Commands;
using School.Attendance.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using Xunit;

namespace School.Attendance.Tests;

public class SchoolCalendarTests
{
    private static (AttendanceDbContext db, Guid tenantId, TenantContext tc) CreateInMemory()
    {
        var tenantId = Guid.CreateVersion7();
        var tc = new TenantContext();
        tc.SetTenantId(tenantId);
        var opts = new DbContextOptionsBuilder<AttendanceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new AttendanceDbContext(opts, tc), tenantId, tc);
    }

    [Fact]
    public async Task SchoolCalendar_ShouldMergeHolidaysAndEventsWithMonthFilterAndDelete()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };

        var holidayHandler = new UpsertSchoolHolidayCommandHandler(db, tc, admin);
        var h1 = await holidayHandler.HandleAsync(new UpsertSchoolHolidayCommand(new DateOnly(2026, 12, 25), "Christmas Day", true));
        h1.IsSuccess.Should().BeTrue();

        var createEvent = new CreateSchoolEventCommandHandler(db, tc, admin);
        var e1 = await createEvent.HandleAsync(new CreateSchoolEventCommand(
            "Winter PTM",
            "Parent-Teacher Meeting for Term 2",
            new DateOnly(2026, 12, 12),
            new DateOnly(2026, 12, 12),
            "PTM",
            "Parents"));
        e1.IsSuccess.Should().BeTrue();

        var e2 = await createEvent.HandleAsync(new CreateSchoolEventCommand(
            "Republic Day Parade Prep",
            null,
            new DateOnly(2027, 1, 20),
            new DateOnly(2027, 1, 22),
            "Cultural",
            "All"));
        e2.IsSuccess.Should().BeTrue();

        var calQuery = new GetSchoolCalendarQueryHandler(db, tc);
        var dec2026 = await calQuery.HandleAsync(new GetSchoolCalendarQuery(2026, 12));
        dec2026.IsSuccess.Should().BeTrue();
        dec2026.Value.Should().HaveCount(2);
        dec2026.Value[0].Title.Should().Be("Winter PTM");
        dec2026.Value[0].ItemType.Should().Be("Event");
        dec2026.Value[1].Title.Should().Be("Christmas Day");
        dec2026.Value[1].ItemType.Should().Be("Holiday");

        var deleteEvent = new DeleteSchoolEventCommandHandler(db, tc);
        var del = await deleteEvent.HandleAsync(new DeleteSchoolEventCommand(e1.Value.Id));
        del.IsSuccess.Should().BeTrue();

        var decAfterDelete = await calQuery.HandleAsync(new GetSchoolCalendarQuery(2026, 12));
        decAfterDelete.Value.Should().ContainSingle(i => i.Title == "Christmas Day");
    }
}
