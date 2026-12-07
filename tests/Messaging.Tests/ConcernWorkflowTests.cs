using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using School.Identity.Contracts;
using School.Messaging.Application.Commands;
using School.Messaging.Application.Queries;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.Messaging.Infrastructure.Services;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.MultiTenancy;

namespace School.Messaging.Tests;

public class ConcernWorkflowTests
{
    private sealed class TestStaffDirectory : IStaffDirectory
    {
        public Dictionary<Guid, StaffDto> SectionClassTeachers { get; } = new();

        public Task<List<StaffDto>> GetActiveStaffAsync(Guid tenantId, string? role = null, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<StaffDto>());

        public Task<StaffDto?> GetByIdAsync(Guid tenantId, Guid staffId, CancellationToken cancellationToken = default)
            => Task.FromResult<StaffDto?>(null);

        public Task<StaffDto?> GetStaffByUserMatchAsync(Guid tenantId, string? email, string? mobile, CancellationToken cancellationToken = default)
            => Task.FromResult<StaffDto?>(null);

        public Task<StaffDto?> GetClassTeacherForSectionAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default)
            => Task.FromResult(SectionClassTeachers.GetValueOrDefault(sectionId));
    }

    private sealed class TestUserDirectory : IUserDirectory
    {
        public Dictionary<string, Guid> RoleUsers { get; } = new();
        public Dictionary<string, Guid> MobileUsers { get; } = new();

        public Task<string?> GetUserMobileAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<IReadOnlyList<Guid>> GetUserIdsByRoleAsync(Guid tenantId, string role, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Guid>>(
                RoleUsers.TryGetValue(role, out var id) ? [id] : Array.Empty<Guid>());

        public Task<IReadOnlyList<Guid>> GetActiveUserIdsAsync(Guid tenantId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Guid>>(Array.Empty<Guid>());

        public Task<Guid?> GetUserIdByMobileAsync(Guid tenantId, string mobile, CancellationToken cancellationToken = default)
            => Task.FromResult(MobileUsers.TryGetValue(mobile, out var id) ? id : (Guid?)null);
    }

    private sealed class TestSystemScope : ISystemScope
    {
        public bool IsActive => true;
        public string Reason => "Test";
        public IDisposable Begin(string reason) => this;
        public void Dispose() { }
    }

    [Fact]
    public async Task CreateConcern_RoutesToClassTeacher_AndIsIdempotentByOperationId()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var parentUserId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var teacherUserId = Guid.CreateVersion7();

        var currentUser = new TestCurrentUser { UserId = parentUserId, TenantId = tenantId, Role = "Parent" };
        var students = new TestStudentDirectory();
        students.Students.Add(new StudentSummaryDto(
            studentId, "2026/01", "Aarav", "Sharma", "Aarav Sharma", Guid.CreateVersion7(), sectionId, "01", null, true));

        var staffDir = new TestStaffDirectory();
        staffDir.SectionClassTeachers[sectionId] = new StaffDto(
            Guid.CreateVersion7(), "EMP-1", "Meera", "Verma", "Meera Verma", "m@school.in", "9876543210", "Teacher", "Class Teacher", null);

        var userDir = new TestUserDirectory();
        userDir.MobileUsers["9876543210"] = teacherUserId;

        var handler = new CreateConcernCommandHandler(
            db, tenantContext, currentUser, students, staffDir, NullLogger<CreateConcernCommandHandler>.Instance, userDir);

        var opId = Guid.CreateVersion7();
        var cmd = new CreateConcernCommand(
            "ClassTeacher", "Academic", "Normal", "Maths Worksheet", "Need extra practice sheet.",
            StudentId: studentId, CallbackRequested: true, CallbackMode: "PhoneCall", PreferredCallbackSlot: "Afternoon", OperationId: opId);

        var first = await handler.HandleAsync(cmd);
        var replay = await handler.HandleAsync(cmd);

        Assert.True(first.IsSuccess);
        Assert.True(replay.IsSuccess);
        Assert.Equal(first.Value.Id, replay.Value.Id);
        Assert.Single(db.Concerns);
        Assert.Equal(teacherUserId, db.Concerns.First().AssignedStaffUserId);
    }

    [Fact]
    public async Task AnonymousConcern_MasksParentAndStudentForStaff_AndHidesInternalNotesFromParent()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var parentUserId = Guid.CreateVersion7();
        var teacherUserId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();

        var concern = Concern.Create(
            tenantId, Guid.CreateVersion7(), "CN-261207-ANON01", parentUserId,
            ConcernRecipientType.ClassTeacher, ConcernCategory.Safety, ConcernPriority.Urgent,
            "Bus stop safety", "Please check bus stop lighting.",
            studentId: Guid.CreateVersion7(), sectionId: sectionId, assignedStaffUserId: teacherUserId, isAnonymous: true);
        db.Concerns.Add(concern);

        var internalNote = ConcernMessage.Create(
            tenantId, concern.Id, Guid.CreateVersion7(), teacherUserId, "Teacher", "Mrs. Verma",
            "Discussing with transport head.", isInternalNote: true);
        var publicReply = ConcernMessage.Create(
            tenantId, concern.Id, Guid.CreateVersion7(), teacherUserId, "Teacher", "Mrs. Verma",
            "We have alerted the transport coordinator.", isInternalNote: false);
        db.ConcernMessages.AddRange(internalNote, publicReply);
        await db.SaveChangesAsync();

        var staffUser = new TestCurrentUser { UserId = teacherUserId, TenantId = tenantId, Role = "Teacher" };
        var staffQuery = new GetConcernDetailQueryHandler(db, tenantContext, staffUser, new TestStudentDirectory());
        var staffResult = await staffQuery.HandleAsync(new GetConcernDetailQuery(concern.Id));

        Assert.True(staffResult.IsSuccess);
        Assert.Equal("Anonymous Parent", staffResult.Value.ParentDisplayName);
        Assert.Null(staffResult.Value.StudentId);
        Assert.Equal(2, staffResult.Value.Messages.Count);

        var parentUser = new TestCurrentUser { UserId = parentUserId, TenantId = tenantId, Role = "Parent" };
        var parentQuery = new GetConcernDetailQueryHandler(db, tenantContext, parentUser, new TestStudentDirectory());
        var parentResult = await parentQuery.HandleAsync(new GetConcernDetailQuery(concern.Id));

        Assert.True(parentResult.IsSuccess);
        Assert.Single(parentResult.Value.Messages);
        Assert.False(parentResult.Value.Messages[0].IsInternalNote);
    }

    [Fact]
    public async Task ParentEscalation_BlockedBefore24Hours_AndAllowedAfter24Hours()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var parentUserId = Guid.CreateVersion7();
        var principalUserId = Guid.CreateVersion7();

        var freshConcern = Concern.Create(
            tenantId, Guid.CreateVersion7(), "CN-261207-FRESH1", parentUserId,
            ConcernRecipientType.ClassTeacher, ConcernCategory.Academic, ConcernPriority.Normal,
            "Homework load", "Too much homework this week.");
        db.Concerns.Add(freshConcern);
        await db.SaveChangesAsync();

        var parentUser = new TestCurrentUser { UserId = parentUserId, TenantId = tenantId, Role = "Parent" };
        var userDir = new TestUserDirectory();
        userDir.RoleUsers["Principal"] = principalUserId;

        var handler = new EscalateConcernCommandHandler(db, tenantContext, parentUser, userDir);
        var earlyResult = await handler.HandleAsync(new EscalateConcernCommand(freshConcern.Id, "Urgent please"));

        Assert.False(earlyResult.IsSuccess);
        Assert.Equal("ESCALATE_TOO_EARLY", earlyResult.Error.Code);

        // Simulate 25 hours old concern via EF property override
        db.Entry(freshConcern).Property(c => c.CreatedAt).CurrentValue = DateTimeOffset.UtcNow.AddHours(-25);
        await db.SaveChangesAsync();

        var allowedResult = await handler.HandleAsync(new EscalateConcernCommand(freshConcern.Id, "No response after 24h"));
        Assert.True(allowedResult.IsSuccess);
        Assert.True(allowedResult.Value.IsEscalated);
        Assert.Equal("Principal", allowedResult.Value.RecipientType);
    }

    [Fact]
    public async Task ProcessConcernSla_AutoEscalatesAfter48h_AndAutoClosesResolvedAfter7Days()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var parentUserId = Guid.CreateVersion7();
        var principalUserId = Guid.CreateVersion7();

        var staleOpen = Concern.Create(
            tenantId, Guid.CreateVersion7(), "CN-261205-OPEN48", parentUserId,
            ConcernRecipientType.ClassTeacher, ConcernCategory.Facilities, ConcernPriority.Normal,
            "Water cooler", "Water cooler near Block B needs repair.");
        db.Concerns.Add(staleOpen);

        var oldResolved = Concern.Create(
            tenantId, Guid.CreateVersion7(), "CN-261125-RES007", parentUserId,
            ConcernRecipientType.SchoolOffice, ConcernCategory.Fees, ConcernPriority.Normal,
            "Receipt copy", "Need duplicate receipt.");
        oldResolved.Resolve();
        db.Concerns.Add(oldResolved);
        await db.SaveChangesAsync();

        db.Entry(staleOpen).Property(c => c.CreatedAt).CurrentValue = DateTimeOffset.UtcNow.AddHours(-49);
        db.Entry(oldResolved).Property(c => c.ResolvedAt).CurrentValue = DateTimeOffset.UtcNow.AddDays(-8);
        await db.SaveChangesAsync();

        var userDir = new TestUserDirectory();
        userDir.RoleUsers["Principal"] = principalUserId;

        var createHandler = new CreateConcernCommandHandler(
            db, tenantContext, new TestCurrentUser { UserId = parentUserId, TenantId = tenantId, Role = "Parent" },
            new TestStudentDirectory(), new TestStaffDirectory(), NullLogger<CreateConcernCommandHandler>.Instance, userDir);

        var syncService = new ConcernSyncService(
            db, createHandler, new TestSystemScope(), NullLogger<ConcernSyncService>.Instance, userDir);

        var summary = await syncService.ProcessConcernSlaAsync();

        Assert.Equal(1, summary.EscalatedCount);
        Assert.Equal(1, summary.AutoClosedCount);
        Assert.True(staleOpen.IsEscalated);
        Assert.Equal(ConcernRecipientType.Principal, staleOpen.RecipientType);
        Assert.Equal(ConcernStatus.Closed, oldResolved.Status);
    }
}
