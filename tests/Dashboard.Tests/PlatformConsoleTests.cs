using FluentAssertions;
using School.Dashboard.Application.Commands;
using School.Dashboard.Application.Queries;
using School.Tenancy.Contracts.DTOs;
using Xunit;

namespace School.Dashboard.Tests;

public class PlatformConsoleTests
{
    [Fact]
    public async Task GetPlatformOverview_ShouldAggregateSchoolCounts_PLT001()
    {
        // Arrange
        var school1Id = Guid.NewGuid();
        var school2Id = Guid.NewGuid();
        var school3Id = Guid.NewGuid();
        var mockTenant = new MockTenantService
        {
            Schools =
            [
                new SchoolDto(school1Id, "DPS Delhi", "DPS01", "CBSE", "Asia/Kolkata", ["en"], "Active", null, 1200, "info@dps.edu", "9876543210", DateTimeOffset.UtcNow),
                new SchoolDto(school2Id, "KV Bangalore", "KV01", "CBSE", "Asia/Kolkata", ["en", "hi"], "Active", null, 800, "info@kv.edu", "9876543211", DateTimeOffset.UtcNow),
                new SchoolDto(school3Id, "St. Xavier's", "STX01", "ICSE", "Asia/Kolkata", ["en"], "Suspended", "Payment overdue", 500, "info@stx.edu", "9876543212", DateTimeOffset.UtcNow)
            ]
        };
        var mockDirectory = new MockStudentDirectory
        {
            StudentCountsByTenant = new Dictionary<Guid, int>
            {
                [school1Id] = 420,
                [school2Id] = 310,
            }
        };

        var handler = new GetPlatformOverviewQueryHandler(mockTenant, mockDirectory);

        // Act
        var result = await handler.HandleAsync(new GetPlatformOverviewQuery());

        // Assert
        result.IsSuccess.Should().BeTrue();
        var overview = result.Value;
        overview.TotalSchools.Should().Be(3);
        overview.ActiveSchools.Should().Be(2);
        overview.SuspendedSchools.Should().Be(1);
        overview.TotalStudents.Should().Be(730); // 420 + 310 + 0 (not MaxStudents)
    }

    [Fact]
    public async Task GetPlatformSchools_ShouldListSchoolsWithActualStudentCountAndMaxStudents_PLT001()
    {
        // Arrange
        var schoolId = Guid.NewGuid();
        var mockTenant = new MockTenantService
        {
            Schools =
            [
                new SchoolDto(schoolId, "St. Mary School", "SMS01", "State", "Asia/Kolkata", ["en"], "Active", null, 1500, "admin@stmary.edu", "9876543213", DateTimeOffset.UtcNow)
            ]
        };
        var mockDirectory = new MockStudentDirectory(); // 0 students enrolled

        var handler = new GetPlatformSchoolsQueryHandler(mockTenant, mockDirectory);

        // Act
        var result = await handler.HandleAsync(new GetPlatformSchoolsQuery());

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        var school = result.Value[0];
        school.SchoolId.Should().Be(schoolId);
        school.SchoolName.Should().Be("St. Mary School");
        school.StudentCount.Should().Be(0);
        school.MaxStudents.Should().Be(1500);
    }

    [Fact]
    public async Task SuspendSchool_ShouldSuspendAndRecordAudit_PLT002()
    {
        // Arrange
        var schoolId = Guid.NewGuid();
        var mockTenant = new MockTenantService
        {
            Schools =
            [
                new SchoolDto(schoolId, "Modern School", "MOD01", "CBSE", "Asia/Kolkata", ["en"], "Active", null, 1000, "admin@modern.edu", "9876543214", DateTimeOffset.UtcNow)
            ]
        };

        var currentUser = new TestCurrentUser { UserId = Guid.NewGuid(), Role = "PlatformAdmin" };
        var auditWriter = new MockAuditWriter();
        var handler = new SuspendSchoolCommandHandler(mockTenant, currentUser, auditWriter);

        // Act
        var result = await handler.HandleAsync(new SuspendSchoolCommand(schoolId, "Violation of terms"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        mockTenant.Schools[0].Status.Should().Be("Suspended");
        mockTenant.Schools[0].SuspensionReason.Should().Be("Violation of terms");

        // Audit check
        auditWriter.RecordedEntries.Should().HaveCount(1);
        auditWriter.RecordedEntries[0].Action.Should().Be("SCHOOL_SUSPENDED");
        auditWriter.RecordedEntries[0].EntityId.Should().Be(schoolId.ToString());
    }

    [Fact]
    public async Task ReactivateSchool_ShouldReactivateAndRecordAudit_PLT002()
    {
        // Arrange
        var schoolId = Guid.NewGuid();
        var mockTenant = new MockTenantService
        {
            Schools =
            [
                new SchoolDto(schoolId, "Modern School", "MOD01", "CBSE", "Asia/Kolkata", ["en"], "Suspended", "Fees pending", 1000, "admin@modern.edu", "9876543214", DateTimeOffset.UtcNow)
            ]
        };

        var currentUser = new TestCurrentUser { UserId = Guid.NewGuid(), Role = "PlatformAdmin" };
        var auditWriter = new MockAuditWriter();
        var handler = new ReactivateSchoolCommandHandler(mockTenant, currentUser, auditWriter);

        // Act
        var result = await handler.HandleAsync(new ReactivateSchoolCommand(schoolId));

        // Assert
        result.IsSuccess.Should().BeTrue();
        mockTenant.Schools[0].Status.Should().Be("Active");
        mockTenant.Schools[0].SuspensionReason.Should().BeNull();

        // Audit check
        auditWriter.RecordedEntries.Should().HaveCount(1);
        auditWriter.RecordedEntries[0].Action.Should().Be("SCHOOL_REACTIVATED");
    }

    [Fact]
    public async Task UpdateSchoolLimits_ShouldUpdateAndRecordAudit_PLT003()
    {
        // Arrange
        var schoolId = Guid.NewGuid();
        var mockTenant = new MockTenantService
        {
            Schools =
            [
                new SchoolDto(schoolId, "City School", "CIT01", "CBSE", "Asia/Kolkata", ["en"], "Active", null, 500, "info@city.edu", "9876543215", DateTimeOffset.UtcNow)
            ]
        };

        var currentUser = new TestCurrentUser { UserId = Guid.NewGuid(), Role = "PlatformAdmin" };
        var auditWriter = new MockAuditWriter();
        var handler = new UpdateSchoolLimitsCommandHandler(mockTenant, currentUser, auditWriter);

        // Act - Upgrade to 1,500 students
        var result = await handler.HandleAsync(new UpdateSchoolLimitsCommand(schoolId, MaxStudents: 1500));

        // Assert
        result.IsSuccess.Should().BeTrue();
        mockTenant.Schools[0].MaxStudents.Should().Be(1500);

        // Audit check
        auditWriter.RecordedEntries.Should().HaveCount(1);
        auditWriter.RecordedEntries[0].Action.Should().Be("LIMITS_UPDATED");
        auditWriter.RecordedEntries[0].EntityId.Should().Be(schoolId.ToString());
    }
}
