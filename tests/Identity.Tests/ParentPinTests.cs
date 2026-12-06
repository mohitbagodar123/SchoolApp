using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using School.Identity.Application.Commands;
using School.Identity.Contracts;
using School.Identity.Domain.Entities;
using School.Identity.Infrastructure.Persistence;
using School.Identity.Infrastructure.Services;
using Xunit;

namespace School.Identity.Tests;

public class ParentPinTests
{
    private static IdentityDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new IdentityDbContext(options);
    }

    private static TokenService CreateTokenService()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = "test_signing_key_at_least_32_characters_long_2026",
            ["Jwt:Issuer"] = "https://vidyalaya.test",
            ["Jwt:Audience"] = "https://vidyalaya.test"
        }).Build();
        return new TokenService(config);
    }

    [Fact]
    public async Task ParentLogin_WithValidMobileAndPin_ShouldSucceed()
    {
        var db = CreateInMemoryDbContext();
        var hasher = new PasswordHasher();
        var tokenService = CreateTokenService();
        var provisioning = new UserProvisioningService(db, hasher);

        var tenantId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();

        var prov = await provisioning.ProvisionOrResetParentAsync(new ProvisionParentAccountRequest(
            TenantId: tenantId,
            GuardianId: guardianId,
            Mobile: "9876543210"));

        prov.IsSuccess.Should().BeTrue();
        prov.Value.TemporaryPin.Should().NotBeNullOrWhiteSpace();
        prov.Value.TemporaryPin!.Length.Should().Be(6);
        prov.Value.MustChangePassword.Should().BeTrue();

        var handler = new ParentLoginCommandHandler(db, hasher, tokenService, NullLogger<ParentLoginCommandHandler>.Instance);
        var loginResult = await handler.HandleAsync(new ParentLoginCommand(
            Mobile: "9876543210",
            Pin: prov.Value.TemporaryPin!,
            DeviceName: "Android Device",
            Platform: "Android"));

        loginResult.IsSuccess.Should().BeTrue();
        loginResult.Value.AccessToken.Should().NotBeNullOrWhiteSpace();
        loginResult.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();
        loginResult.Value.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public async Task ParentLogin_With5WrongPins_ShouldLockAccount()
    {
        var db = CreateInMemoryDbContext();
        var hasher = new PasswordHasher();
        var tokenService = CreateTokenService();

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Mobile = "+919876543211",
            PasswordHash = hasher.HashPassword("654321"),
            FailedLoginAttempts = 4
        };
        db.Users.Add(user);
        db.Memberships.Add(new Membership
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = Guid.CreateVersion7(),
            Role = MembershipRoles.Parent,
            Status = MembershipStatus.Active
        });
        await db.SaveChangesAsync();

        var handler = new ParentLoginCommandHandler(db, hasher, tokenService, NullLogger<ParentLoginCommandHandler>.Instance);
        var result = await handler.HandleAsync(new ParentLoginCommand("9876543211", "000000", "Phone", "Android"));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ACCOUNT_LOCKED");
    }

    [Fact]
    public async Task ChangePin_WithValidCurrentPin_ShouldUpdateHashAndClearMustChangePassword()
    {
        var db = CreateInMemoryDbContext();
        var hasher = new PasswordHasher();
        var userId = Guid.CreateVersion7();

        db.Users.Add(new User
        {
            Id = userId,
            Mobile = "+919876543212",
            PasswordHash = hasher.HashPassword("111222"),
            MustChangePassword = true
        });
        await db.SaveChangesAsync();

        var currentUser = new StubCurrentUser(userId);
        var handler = new ChangePinCommandHandler(db, currentUser, hasher, NullLogger<ChangePinCommandHandler>.Instance);

        var result = await handler.HandleAsync(new ChangePinCommand("111222", "334455"));

        result.IsSuccess.Should().BeTrue();
        var updated = await db.Users.FirstAsync(u => u.Id == userId);
        updated.MustChangePassword.Should().BeFalse();
        hasher.VerifyPassword("334455", updated.PasswordHash!).Should().BeTrue();
    }

    private sealed class StubCurrentUser(Guid userId) : ICurrentUser
    {
        public Guid? UserId => userId;
        public Guid? TenantId => Guid.Empty;
        public string? Role => MembershipRoles.Parent;
        public Guid? MembershipId => null;
        public Guid? DeviceId => null;
        public int? PermissionVersion => 1;
        public bool IsAuthenticated => true;
    }
}
