using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using School.Dashboard.Application.Commands;
using School.Dashboard.Application.Queries;
using Xunit;

namespace School.Dashboard.Tests;

public class SubstituteGrantTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public async Task CreateSubstituteGrant_ShouldCreateAndAudit_ADM003()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var currentUser = new TestCurrentUser { UserId = Guid.NewGuid(), Role = "SchoolAdmin" };
        var auditWriter = new MockAuditWriter();

        var handler = new CreateSubstituteGrantCommandHandler(db, tenantContext, currentUser, auditWriter);

        var sectionId = Guid.NewGuid();
        var substituteTeacherId = Guid.NewGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var command = new CreateSubstituteGrantCommand(
            sectionId,
            substituteTeacherId,
            today,
            today.AddDays(2),
            "Regular teacher on medical leave");

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.SectionId.Should().Be(sectionId);
        result.Value.SubstituteTeacherUserId.Should().Be(substituteTeacherId);
        result.Value.StartDate.Should().Be(today);
        result.Value.EndDate.Should().Be(today.AddDays(2));
        result.Value.IsActive.Should().BeTrue();

        var saved = await db.SubstituteGrants.FirstOrDefaultAsync(g => g.Id == result.Value.Id);
        saved.Should().NotBeNull();
        saved!.IsEligible(today).Should().BeTrue();
        saved.IsEligible(today.AddDays(1)).Should().BeTrue();
        saved.IsEligible(today.AddDays(3)).Should().BeFalse(); // Out of range

        // Verify Audit Log
        auditWriter.RecordedEntries.Should().HaveCount(1);
        auditWriter.RecordedEntries[0].Action.Should().Be("SUBSTITUTE_GRANTED");
    }

    [Fact]
    public async Task CreateSubstituteGrant_WithInvalidDates_ShouldFail()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var currentUser = new TestCurrentUser();
        var auditWriter = new MockAuditWriter();

        var handler = new CreateSubstituteGrantCommandHandler(db, tenantContext, currentUser, auditWriter);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var command = new CreateSubstituteGrantCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            today,
            today.AddDays(-1), // End before start
            "Invalid dates");

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("INVALID_DATES");
    }

    [Fact]
    public async Task RevokeSubstituteGrant_ShouldDeactivateGrant()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var currentUser = new TestCurrentUser();
        var auditWriter = new MockAuditWriter();

        var createHandler = new CreateSubstituteGrantCommandHandler(db, tenantContext, currentUser, auditWriter);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var created = await createHandler.HandleAsync(new CreateSubstituteGrantCommand(
            Guid.NewGuid(), Guid.NewGuid(), today, today.AddDays(1), "Leave"));

        var revokeHandler = new RevokeSubstituteGrantCommandHandler(db, tenantContext);

        // Act
        var result = await revokeHandler.HandleAsync(new RevokeSubstituteGrantCommand(created.Value.Id));

        // Assert
        result.IsSuccess.Should().BeTrue();
        var grant = await db.SubstituteGrants.FirstAsync(g => g.Id == created.Value.Id);
        grant.IsActive.Should().BeFalse();
        grant.IsEligible(today).Should().BeFalse();
    }

    [Fact]
    public async Task GetSubstituteGrantsQuery_ShouldFilterByDate()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var currentUser = new TestCurrentUser();
        var auditWriter = new MockAuditWriter();

        var createHandler = new CreateSubstituteGrantCommandHandler(db, tenantContext, currentUser, auditWriter);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Grant 1: Today to Today+1
        await createHandler.HandleAsync(new CreateSubstituteGrantCommand(
            Guid.NewGuid(), Guid.NewGuid(), today, today.AddDays(1), "Leave 1"));

        // Grant 2: Today+5 to Today+7 (future)
        await createHandler.HandleAsync(new CreateSubstituteGrantCommand(
            Guid.NewGuid(), Guid.NewGuid(), today.AddDays(5), today.AddDays(7), "Leave 2"));

        var queryHandler = new GetSubstituteGrantsQueryHandler(db, tenantContext);

        // Act - Query on today
        var resultToday = await queryHandler.HandleAsync(new GetSubstituteGrantsQuery(OnDate: today));

        // Assert
        resultToday.IsSuccess.Should().BeTrue();
        resultToday.Value.Should().HaveCount(1);
    }
}
