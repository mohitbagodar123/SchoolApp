using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Identity.Contracts;
using School.Records.Application.Commands.Guardians;
using School.Records.Domain.Entities;
using School.Records.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using Xunit;

namespace School.Records.Tests;

public class SecurityRegressionTests
{
    [Fact]
    public async Task RecordConsent_ByDifferentGuardian_ShouldFailWithAccessDenied()
    {
        var tenantId = Guid.CreateVersion7();
        var tenantContext = new TestTenantContext { TenantId = tenantId };
        var options = new DbContextOptionsBuilder<RecordsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new RecordsDbContext(options, tenantContext);
        var studentId = Guid.CreateVersion7();
        var guardian = new Guardian
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Mobile = "+919876543210",
            FirstName = "Asha",
            LastName = "Sharma"
        };
        db.Guardians.Add(guardian);
        db.GuardianStudentLinks.Add(new GuardianStudentLink
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StudentId = studentId,
            GuardianId = guardian.Id,
            Relationship = "Mother"
        });
        await db.SaveChangesAsync();

        var handler = new RecordConsentCommandHandler(
            db,
            tenantContext,
            NullLogger<RecordConsentCommandHandler>.Instance,
            new TestCurrentUser { TenantId = tenantId, UserId = Guid.CreateVersion7(), Role = "Parent" },
            new TestUserDirectory("+919999999999"));

        var result = await handler.HandleAsync(new RecordConsentCommand(
            studentId,
            guardian.Id,
            "SmsAlerts",
            "v1",
            "Agreed"));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ACCESS_DENIED");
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

    private sealed class TestUserDirectory(string? mobile) : IUserDirectory
    {
        public Task<string?> GetUserMobileAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(mobile);

        public Task<IReadOnlyList<Guid>> GetUserIdsByRoleAsync(Guid tenantId, string role, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<Guid>> GetActiveUserIdsAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);
    }
}
