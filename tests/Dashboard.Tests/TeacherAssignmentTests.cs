using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using School.Dashboard.Application.Commands;
using School.Dashboard.Application.Queries;
using Xunit;

namespace School.Dashboard.Tests;

public class TeacherAssignmentTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public async Task AssignTeacher_ShouldCreateAssignmentAndAudit_ADM002()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var currentUser = new TestCurrentUser { UserId = Guid.NewGuid(), Role = "SchoolAdmin" };
        var auditWriter = new MockAuditWriter();

        var handler = new AssignTeacherCommandHandler(db, tenantContext, currentUser, auditWriter);

        var classId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();

        var command = new AssignTeacherCommand(classId, sectionId, teacherId, subjectId, IsClassTeacher: false);

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TeacherUserId.Should().Be(teacherId);
        result.Value.SectionId.Should().Be(sectionId);
        result.Value.SubjectId.Should().Be(subjectId);
        result.Value.IsClassTeacher.Should().BeFalse();

        // Verify in DB
        var saved = await db.TeacherAssignments.FirstOrDefaultAsync(a => a.Id == result.Value.Id);
        saved.Should().NotBeNull();

        // Verify Audit Log
        auditWriter.RecordedEntries.Should().HaveCount(1);
        auditWriter.RecordedEntries[0].Action.Should().Be("TEACHER_ASSIGNED");
        auditWriter.RecordedEntries[0].ActorRole.Should().Be("SchoolAdmin");
    }

    [Fact]
    public async Task AssignTeacher_DesignatingNewClassTeacher_ShouldUnsetPreviousClassTeacher_ADM002()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var currentUser = new TestCurrentUser { UserId = Guid.NewGuid(), Role = "SchoolAdmin" };
        var auditWriter = new MockAuditWriter();

        var handler = new AssignTeacherCommandHandler(db, tenantContext, currentUser, auditWriter);

        var classId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var teacher1Id = Guid.NewGuid();
        var teacher2Id = Guid.NewGuid();

        // 1. Assign Teacher 1 as Class Teacher
        await handler.HandleAsync(new AssignTeacherCommand(classId, sectionId, teacher1Id, IsClassTeacher: true));

        var assignment1 = await db.TeacherAssignments.FirstAsync(a => a.TeacherUserId == teacher1Id);
        assignment1.IsClassTeacher.Should().BeTrue();

        // 2. Assign Teacher 2 as Class Teacher for the same section
        await handler.HandleAsync(new AssignTeacherCommand(classId, sectionId, teacher2Id, IsClassTeacher: true));

        // Assert - Teacher 1 should no longer be class teacher
        var updatedAssignment1 = await db.TeacherAssignments.FirstAsync(a => a.TeacherUserId == teacher1Id);
        updatedAssignment1.IsClassTeacher.Should().BeFalse();

        // Teacher 2 should now be class teacher
        var assignment2 = await db.TeacherAssignments.FirstAsync(a => a.TeacherUserId == teacher2Id);
        assignment2.IsClassTeacher.Should().BeTrue();
    }

    [Fact]
    public async Task GetTeacherAssignmentsQuery_ShouldFilterCorrectly()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var currentUser = new TestCurrentUser { UserId = Guid.NewGuid(), Role = "SchoolAdmin" };
        var auditWriter = new MockAuditWriter();

        var assignHandler = new AssignTeacherCommandHandler(db, tenantContext, currentUser, auditWriter);

        var sectionA = Guid.NewGuid();
        var sectionB = Guid.NewGuid();
        var teacherId = Guid.NewGuid();

        await assignHandler.HandleAsync(new AssignTeacherCommand(Guid.NewGuid(), sectionA, teacherId));
        await assignHandler.HandleAsync(new AssignTeacherCommand(Guid.NewGuid(), sectionB, teacherId));
        await assignHandler.HandleAsync(new AssignTeacherCommand(Guid.NewGuid(), sectionB, Guid.NewGuid()));

        var queryHandler = new GetTeacherAssignmentsQueryHandler(db, tenantContext);

        // Act - Query by sectionB
        var sectionBResults = await queryHandler.HandleAsync(new GetTeacherAssignmentsQuery(SectionId: sectionB));

        // Assert
        sectionBResults.IsSuccess.Should().BeTrue();
        sectionBResults.Value.Should().HaveCount(2);

        // Act - Query by teacherId
        var teacherResults = await queryHandler.HandleAsync(new GetTeacherAssignmentsQuery(TeacherUserId: teacherId));

        // Assert
        teacherResults.IsSuccess.Should().BeTrue();
        teacherResults.Value.Should().HaveCount(2);
    }

    [Fact]
    public async Task RemoveTeacherAssignment_ShouldDeleteAssignment()
    {
        // Arrange
        using var db = TestFixtures.CreateDashboardDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var currentUser = new TestCurrentUser { UserId = Guid.NewGuid(), Role = "SchoolAdmin" };
        var auditWriter = new MockAuditWriter();

        var assignHandler = new AssignTeacherCommandHandler(db, tenantContext, currentUser, auditWriter);
        var created = await assignHandler.HandleAsync(new AssignTeacherCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));

        var removeHandler = new RemoveTeacherAssignmentCommandHandler(db, tenantContext);

        // Act
        var result = await removeHandler.HandleAsync(new RemoveTeacherAssignmentCommand(created.Value.Id));

        // Assert
        result.IsSuccess.Should().BeTrue();
        var inDb = await db.TeacherAssignments.FirstOrDefaultAsync(a => a.Id == created.Value.Id);
        inDb.Should().BeNull();
    }
}
