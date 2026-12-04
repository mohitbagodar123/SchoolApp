using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.Identity.Application.Commands;
using School.Identity.Contracts;
using School.Identity.Domain.Entities;
using School.Identity.Infrastructure.Persistence;
using School.Identity.Infrastructure.Services;
using School.SharedKernel.MultiTenancy;
using Xunit;

namespace School.Identity.Tests;

public class SuperAdminMfaTests
{
    private sealed class NoOpAuditWriter : IAuditWriter
    {
        public List<CreateAuditEntryDto> Entries { get; } = [];

        public Task WriteAsync(CreateAuditEntryDto entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }

        public Task<List<AuditLogDto>> QueryLogsAsync(Guid tenantId, AuditLogFilterDto filter, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<AuditLogDto>());
    }

    private sealed class StubCurrentUser : ICurrentUser
    {
        public bool IsAuthenticated => UserId.HasValue;
        public Guid? UserId { get; set; }
        public Guid? TenantId { get; set; }
        public string? Role { get; set; }
        public Guid? MembershipId { get; set; }
        public Guid? DeviceId { get; set; }
        public int? PermissionVersion => 1;
    }

    private static IdentityDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new IdentityDbContext(options);
    }

    private static IConfiguration CreateConfig(string masterPin = "987654") =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = "test_signing_key_at_least_32_characters_long_2026",
            ["Jwt:Issuer"] = "https://vidyalaya.test",
            ["Jwt:Audience"] = "https://vidyalaya.test",
            ["SuperAdmin:MasterPin"] = masterPin
        }).Build();

    [Fact]
    public async Task SuperAdmin_StaffLogin_ShouldRequireMfaInsteadOfIssuingJwt()
    {
        var db = CreateDb();
        var hasher = new PasswordHasher();
        var config = CreateConfig();
        var tokenService = new TokenService(config);
        var handler = new StaffLoginCommandHandler(db, hasher, tokenService, NullLogger<StaffLoginCommandHandler>.Instance);

        db.Users.Add(new User
        {
            Id = Guid.CreateVersion7(),
            Email = "founder@vidyalaya.local",
            Mobile = "+910000000000",
            PasswordHash = hasher.HashPassword("SuperPass@123"),
            IsSuperAdmin = true
        });
        await db.SaveChangesAsync();

        var result = await handler.HandleAsync(new StaffLoginCommand("founder@vidyalaya.local", "SuperPass@123", "Laptop", "Windows"));

        result.IsSuccess.Should().BeTrue();
        result.Value.MfaRequired.Should().BeTrue();
        result.Value.MfaChallengeToken.Should().NotBeNullOrWhiteSpace();
        result.Value.AccessToken.Should().BeEmpty();
    }

    [Fact]
    public async Task VerifySuperAdminMfa_WithValidMasterPin_ShouldIssue4HourSessionAndAudit()
    {
        var db = CreateDb();
        var hasher = new PasswordHasher();
        var config = CreateConfig("987654");
        var tokenService = new TokenService(config);
        var audit = new NoOpAuditWriter();

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = "founder@vidyalaya.local",
            Mobile = "+910000000000",
            PasswordHash = hasher.HashPassword("SuperPass@123"),
            IsSuperAdmin = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var challenge = tokenService.GenerateMfaChallengeToken(user.Id, "Laptop", "Windows");
        var handler = new VerifySuperAdminMfaCommandHandler(
            db, tokenService, hasher, config, audit, new SystemScope(), NullLogger<VerifySuperAdminMfaCommandHandler>.Instance);

        var result = await handler.HandleAsync(new VerifySuperAdminMfaCommand(challenge, "987654", "Laptop", "Windows"));

        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().NotBeNullOrWhiteSpace();
        result.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();
        audit.Entries.Should().ContainSingle(e => e.Action == "SUPERADMIN_LOGIN_SUCCESS");

        var session = await db.DeviceSessions.SingleAsync();
        (session.ExpiresAt - session.CreatedAt).TotalHours.Should().BeApproximately(4.0, 0.1);
    }

    [Fact]
    public async Task VerifySuperAdminMfa_With3WrongPins_ShouldLockAccount()
    {
        var db = CreateDb();
        var hasher = new PasswordHasher();
        var config = CreateConfig("987654");
        var tokenService = new TokenService(config);
        var audit = new NoOpAuditWriter();

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = "founder@vidyalaya.local",
            Mobile = "+910000000000",
            PasswordHash = hasher.HashPassword("SuperPass@123"),
            IsSuperAdmin = true,
            FailedLoginAttempts = 2
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var challenge = tokenService.GenerateMfaChallengeToken(user.Id, "Laptop", "Windows");
        var handler = new VerifySuperAdminMfaCommandHandler(
            db, tokenService, hasher, config, audit, new SystemScope(), NullLogger<VerifySuperAdminMfaCommandHandler>.Instance);

        var result = await handler.HandleAsync(new VerifySuperAdminMfaCommand(challenge, "000000"));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ACCOUNT_LOCKED");
        audit.Entries.Should().ContainSingle(e => e.Action == "SUPERADMIN_MFA_FAILED");
    }

    [Fact]
    public async Task ChangePassword_WithValidCurrentPassword_ShouldClearMustChangePassword()
    {
        var db = CreateDb();
        var hasher = new PasswordHasher();
        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = "principal@school.edu.in",
            Mobile = "+919876543210",
            PasswordHash = hasher.HashPassword("TempPass@123"),
            MustChangePassword = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var currentUser = new StubCurrentUser { UserId = user.Id, Role = MembershipRoles.Principal };
        var handler = new ChangePasswordCommandHandler(db, currentUser, hasher, NullLogger<ChangePasswordCommandHandler>.Instance);

        var result = await handler.HandleAsync(new ChangePasswordCommand("TempPass@123", "NewStrong@456"));

        result.IsSuccess.Should().BeTrue();
        var updated = await db.Users.SingleAsync();
        updated.MustChangePassword.Should().BeFalse();
        hasher.VerifyPassword("NewStrong@456", updated.PasswordHash!).Should().BeTrue();
    }
}
