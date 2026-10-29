using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Queries;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Enums;
using School.Records.Contracts.DTOs;
using Xunit;

namespace School.Attendance.Tests;

public class OfflineSyncTests
{
    [Fact]
    public async Task SyncPush_WithDuplicateOpId_ShouldReturnDuplicateWithoutReapplying()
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

        var syncHandler = new SyncPushCommandHandler(
            db,
            tenantContext,
            admin,
            new TestSchoolSettingsService(),
            new TestOutboxWriter(),
            NullLogger<SyncPushCommandHandler>.Instance);

        var opId = Guid.CreateVersion7();
        var payloadJson = JsonSerializer.SerializeToElement(new
        {
            entryId,
            status = "Absent",
            remarks = "Medical leave",
            reason = "Approved medical certificate presented"
        });

        var op = new SyncPushOperationDto(
            opId,
            "attendance_entry",
            "update",
            DateTimeOffset.UtcNow,
            payloadJson);

        var command = new SyncPushCommand(Guid.NewGuid(), "1.0.0", [op]);

        // First push
        var firstResult = await syncHandler.HandleAsync(command);
        firstResult.IsSuccess.Should().BeTrue();
        firstResult.Value.Results[0].Status.Should().Be("applied");

        // Second push with same opId (ATT-006)
        var secondResult = await syncHandler.HandleAsync(command);

        // Assert
        secondResult.IsSuccess.Should().BeTrue();
        secondResult.Value.Results[0].Status.Should().Be("duplicate");
        secondResult.Value.Results[0].OpId.Should().Be(opId);

        // Audit count should be 1 (not duplicated)
        db.Audits.Count(a => a.EntryId == entryId).Should().Be(1);
    }

    [Fact]
    public async Task SyncPush_BatchWithValidAndInvalidOps_ShouldNeverBeAllOrNothing()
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

        var syncHandler = new SyncPushCommandHandler(
            db,
            tenantContext,
            admin,
            new TestSchoolSettingsService(),
            new TestOutboxWriter(),
            NullLogger<SyncPushCommandHandler>.Instance);

        // Valid op
        var validOpId = Guid.CreateVersion7();
        var validPayload = JsonSerializer.SerializeToElement(new
        {
            entryId,
            status = "Late",
            remarks = "Delayed",
            reason = "Bus delayed by traffic"
        });
        var validOp = new SyncPushOperationDto(validOpId, "attendance_entry", "update", DateTimeOffset.UtcNow, validPayload);

        // Invalid op (non-existent entry)
        var invalidOpId = Guid.CreateVersion7();
        var invalidPayload = JsonSerializer.SerializeToElement(new
        {
            entryId = Guid.NewGuid(),
            status = "Absent",
            reason = "Non-existent entry test"
        });
        var invalidOp = new SyncPushOperationDto(invalidOpId, "attendance_entry", "update", DateTimeOffset.UtcNow, invalidPayload);

        var batchCommand = new SyncPushCommand(Guid.NewGuid(), "1.0.0", [validOp, invalidOp]);

        // Act
        var result = await syncHandler.HandleAsync(batchCommand);

        // Assert (ATT-006: batch is never all-or-nothing)
        result.IsSuccess.Should().BeTrue();
        result.Value.Results.Should().HaveCount(2);

        var validResult = result.Value.Results.First(r => r.OpId == validOpId);
        validResult.Status.Should().Be("applied");

        var invalidResult = result.Value.Results.First(r => r.OpId == invalidOpId);
        invalidResult.Status.Should().Be("rejected");
        invalidResult.ErrorCode.Should().Be("ENTRY_NOT_FOUND");

        // The valid entry was applied
        var entry = db.Entries.First(e => e.Id == entryId);
        entry.Status.Should().Be(AttendanceStatus.Late);
    }

    [Fact]
    public async Task SyncPull_ShouldReturnDeltaRecordsBeyondCursor()
    {
        // Arrange
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var sectionId = Guid.CreateVersion7();
        var student1 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-1", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true);
        var student2 = new StudentSummaryDto(Guid.CreateVersion7(), "ADM-2", "Diya", "Patel", "Diya Patel", Guid.NewGuid(), sectionId, "2", null, true);
        var directory = new TestStudentDirectory { Students = [student1, student2] };

        var queryHandler = new GetOrCreateAttendanceSessionQueryHandler(
            db, tenantContext, admin, directory, NullLogger<GetOrCreateAttendanceSessionQueryHandler>.Instance);
        await queryHandler.HandleAsync(new GetOrCreateAttendanceSessionQuery(sectionId, new DateOnly(2026, 10, 29)));

        var pullHandler = new SyncPullQueryHandler(db, tenantContext);

        // Act: pull from cursor 0
        var pullResult = await pullHandler.HandleAsync(new SyncPullQuery("attendance", 0, 50));

        // Assert (ATT-005, ATT-006)
        pullResult.IsSuccess.Should().BeTrue();
        pullResult.Value.Items.Should().HaveCount(2);
        pullResult.Value.NextCursor.Should().BeGreaterThan(0);

        // Second pull with advanced cursor
        var secondPull = await pullHandler.HandleAsync(new SyncPullQuery("attendance", pullResult.Value.NextCursor, 50));
        secondPull.IsSuccess.Should().BeTrue();
        secondPull.Value.Items.Should().BeEmpty();
    }
}
