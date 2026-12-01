using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Commands;
using School.Academics.Domain.Entities;
using School.Academics.Infrastructure.Persistence;
using School.Identity.Contracts;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using Xunit;

namespace School.Academics.Tests;

public class SecurityRegressionTests
{
    [Fact]
    public async Task ApproveMarkSheet_BySameUserWhoSubmitted_ShouldFailWithSelfApprovalForbidden()
    {
        var tenantId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var options = new DbContextOptionsBuilder<AcademicsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AcademicsDbContext(options, tenantContext);
        var sheet = MarkSheet.Create(tenantId, Guid.CreateVersion7(), Guid.CreateVersion7());
        sheet.Submit(userId, DateTimeOffset.UtcNow);
        db.MarkSheets.Add(sheet);
        await db.SaveChangesAsync();

        var handler = new ApproveMarkSheetCommandHandler(
            db,
            tenantContext,
            new TestCurrentUser { TenantId = tenantId, UserId = userId, Role = "SchoolAdmin" });

        var result = await handler.HandleAsync(new ApproveMarkSheetCommand(sheet.Id));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SELF_APPROVAL_FORBIDDEN");
    }

    private sealed class TestTenantContext : ITenantContext
    {
        public Guid? TenantId { get; set; }
        public bool HasTenant => TenantId.HasValue && TenantId.Value != Guid.Empty;
    }

    private sealed class TestCurrentUser : ICurrentUser
    {
        public Guid? UserId { get; set; }
        public Guid? TenantId { get; set; }
        public string? Role { get; set; }
        public Guid? MembershipId { get; set; } = Guid.CreateVersion7();
        public Guid? DeviceId { get; set; } = Guid.CreateVersion7();
        public int? PermissionVersion { get; set; } = 1;
        public bool IsAuthenticated { get; set; } = true;
    }
}
