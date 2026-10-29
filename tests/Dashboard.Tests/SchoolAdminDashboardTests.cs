using FluentAssertions;
using School.Attendance.Contracts.DTOs;
using School.Dashboard.Application.Queries;
using Xunit;

namespace School.Dashboard.Tests;

public class SchoolAdminDashboardTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public async Task GetSchoolAdminDashboard_ShouldCombineMetricsAccurately_ADM001()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };

        var mockAttendance = new MockAttendanceService
        {
            DailySummary = new DailyAttendanceSummaryDto(600, 570, 30, 95.0),
            MissingSections =
            [
                new MissingAttendanceSectionDto(Guid.NewGuid(), "Sec-A", "Class 10", Guid.NewGuid(), "Mr. Sharma", DateOnly.FromDateTime(DateTime.UtcNow), null)
            ]
        };

        var mockAcademics = new MockAcademicsService
        {
            PendingMarks = new School.Academics.Contracts.DTOs.PendingMarkSheetsDto(3, 2, 1)
        };

        var mockMessaging = new MockMessagingService
        {
            DeliveryStats = new School.Messaging.Contracts.DTOs.DailyDeliveryStatsDto(570, 560, 10, 45)
        };

        var mockDirectory = new MockStudentDirectory
        {
            ActiveStudentCount = 600,
            ActiveStaffCount = 40
        };

        var handler = new GetSchoolAdminDashboardQueryHandler(
            db,
            tenantContext,
            mockAttendance,
            mockAcademics,
            mockMessaging,
            mockDirectory);

        // Act
        var result = await handler.HandleAsync(new GetSchoolAdminDashboardQuery());

        // Assert
        result.IsSuccess.Should().BeTrue();
        var dashboard = result.Value;

        // Attendance stats
        dashboard.AttendanceToday.TotalStudents.Should().Be(600);
        dashboard.AttendanceToday.PresentCount.Should().Be(570);
        dashboard.AttendanceToday.AbsentCount.Should().Be(30);
        dashboard.AttendanceToday.AttendancePercentage.Should().Be(95.0);

        // Missing submissions
        dashboard.MissingAttendanceSections.Should().HaveCount(1);
        dashboard.MissingAttendanceSections[0].SectionName.Should().Be("Sec-A");

        // Pending mark sheets
        dashboard.PendingMarkSheets.DraftCount.Should().Be(3);
        dashboard.PendingMarkSheets.SubmittedCount.Should().Be(2);
        dashboard.PendingMarkSheets.ApprovedCount.Should().Be(1);

        // Delivery stats
        dashboard.DeliveryStatsToday.TotalSent.Should().Be(570);
        dashboard.DeliveryStatsToday.Delivered.Should().Be(560);
        dashboard.DeliveryStatsToday.Failed.Should().Be(10);
        dashboard.DeliveryStatsToday.Unread.Should().Be(45);

        // Directory totals
        dashboard.TotalActiveStudents.Should().Be(600);
        dashboard.TotalActiveTeachers.Should().Be(40);
    }

    [Fact]
    public async Task GetSchoolAdminDashboard_ShouldFailWhenTenantMissing()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = null }; // Missing tenant

        var handler = new GetSchoolAdminDashboardQueryHandler(
            db,
            tenantContext,
            new MockAttendanceService(),
            new MockAcademicsService(),
            new MockMessagingService(),
            new MockStudentDirectory());

        // Act
        var result = await handler.HandleAsync(new GetSchoolAdminDashboardQuery());

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("TENANT_REQUIRED");
    }
}
