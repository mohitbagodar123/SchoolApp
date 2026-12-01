using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using School.Audit.Application.Commands;
using School.Audit.Application.Queries;
using School.Audit.Contracts.DTOs;
using School.Audit.Domain.Entities;
using School.Audit.Infrastructure.Services;
using Xunit;

namespace School.Audit.Tests;

public class AuditLogTests
{
    private readonly Guid _tenantId = Guid.NewGuid();

    [Fact]
    public async Task RecordAuditEntry_ShouldCreateAppendOnlyAuditLog_ADM004()
    {
        // Arrange
        using var db = TestFixtures.CreateAuditDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var handler = new RecordAuditEntryCommandHandler(db);

        var actorUserId = Guid.NewGuid();
        var command = new RecordAuditEntryCommand(new CreateAuditEntryDto(
            _tenantId,
            actorUserId,
            "SchoolAdmin",
            "MARKS_PUBLISHED",
            "MarkSheet",
            Guid.NewGuid().ToString(),
            BeforeStateJson: "{\"status\":\"Approved\"}",
            AfterStateJson: "{\"status\":\"Published\"}",
            IpAddress: "192.168.1.50",
            UserAgent: "Mozilla/5.0",
            CorrelationId: "corr-12345"));

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();

        var entry = await db.AuditLogs.FirstOrDefaultAsync(a => a.Id == result.Value);
        entry.Should().NotBeNull();
        entry!.Action.Should().Be("MARKS_PUBLISHED");
        entry.ActorRole.Should().Be("SchoolAdmin");
        entry.ActorUserId.Should().Be(actorUserId);
        entry.BeforeStateJson.Should().Be("{\"status\":\"Approved\"}");
        entry.AfterStateJson.Should().Be("{\"status\":\"Published\"}");
        entry.IpAddress.Should().Be("192.168.1.50");
        entry.CorrelationId.Should().Be("corr-12345");
    }

    [Fact]
    public async Task QueryAuditLogs_ShouldFilterByActionAndActor_ADM005()
    {
        // Arrange
        using var db = TestFixtures.CreateAuditDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };

        var actor1 = Guid.NewGuid();
        var actor2 = Guid.NewGuid();

        db.AuditLogs.AddRange(
            AuditLog.Create(_tenantId, actor1, "Teacher", "ATTENDANCE_SUBMITTED", "AttendanceSession", "sess-1"),
            AuditLog.Create(_tenantId, actor1, "Teacher", "ATTENDANCE_SUBMITTED", "AttendanceSession", "sess-2"),
            AuditLog.Create(_tenantId, actor2, "Principal", "MARKS_APPROVED", "MarkSheet", "sheet-1")
        );
        await db.SaveChangesAsync();

        var handler = new GetAuditLogsQueryHandler(db, tenantContext);

        // Act - Filter by actor1 and action
        var query = new GetAuditLogsQuery(new AuditLogFilterDto(
            ActorUserId: actor1,
            Action: "ATTENDANCE_SUBMITTED"));

        var result = await handler.HandleAsync(query);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Should().OnlyContain(l => l.ActorUserId == actor1 && l.Action == "ATTENDANCE_SUBMITTED");
    }

    [Fact]
    public async Task QueryAuditLogs_ShouldIsolateAcrossTenants()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var otherTenantId = Guid.NewGuid();

        // Seed logs for both tenants
        using (var seedDb = TestFixtures.CreateAuditDbContext(_tenantId, dbName))
        {
            seedDb.AuditLogs.AddRange(
                AuditLog.Create(_tenantId, Guid.NewGuid(), "Admin", "SETTINGS_UPDATED", "SchoolSettings", "set-1"),
                AuditLog.Create(otherTenantId, Guid.NewGuid(), "Admin", "SETTINGS_UPDATED", "SchoolSettings", "set-2")
            );
            await seedDb.SaveChangesAsync();
        }

        // Query as _tenantId
        using var tenantDb = TestFixtures.CreateAuditDbContext(_tenantId, dbName);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var handler = new GetAuditLogsQueryHandler(tenantDb, tenantContext);

        // Act
        var result = await handler.HandleAsync(new GetAuditLogsQuery(new AuditLogFilterDto()));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value[0].EntityId.Should().Be("set-1");
    }

    [Fact]
    public async Task AuditWriter_WriteAsync_And_QueryLogsAsync_ShouldWorkSeamlessly()
    {
        // Arrange
        using var db = TestFixtures.CreateAuditDbContext(_tenantId);
        var tenantContext = new TestTenantContext { TenantId = _tenantId };
        var recordHandler = new RecordAuditEntryCommandHandler(db);
        var queryHandler = new GetAuditLogsQueryHandler(db, tenantContext);
        var auditWriter = new AuditWriter(recordHandler, queryHandler, tenantContext);

        var studentId = Guid.NewGuid().ToString();

        // Act - Write audit
        await auditWriter.WriteAsync(new CreateAuditEntryDto(
            _tenantId,
            Guid.NewGuid(),
            "Clerk",
            "STUDENT_ENROLLED",
            "Student",
            studentId,
            AfterStateJson: "{\"AdmissionNumber\":\"2026/001\"}"));

        // Act - Query audit
        var logs = await auditWriter.QueryLogsAsync(_tenantId, new AuditLogFilterDto(EntityName: "Student"));

        // Assert
        logs.Should().HaveCount(1);
        logs[0].EntityId.Should().Be(studentId);
        logs[0].Action.Should().Be("STUDENT_ENROLLED");
    }

    [Fact]
    public async Task AuditDbContext_WhenTenantIdIsNull_ShouldFailClosedAndReturnZeroRows()
    {
        var dbName = Guid.NewGuid().ToString();
        using (var seedDb = TestFixtures.CreateAuditDbContext(_tenantId, dbName))
        {
            seedDb.AuditLogs.Add(AuditLog.Create(_tenantId, Guid.NewGuid(), "Admin", "LOGIN", "User", "u-1"));
            await seedDb.SaveChangesAsync();
        }

        var options = new DbContextOptionsBuilder<School.Audit.Infrastructure.Persistence.AuditDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        using var unsetDb = new School.Audit.Infrastructure.Persistence.AuditDbContext(options, new TestTenantContext { TenantId = null });
        var rows = await unsetDb.AuditLogs.ToListAsync();
        rows.Should().BeEmpty();
    }
}
