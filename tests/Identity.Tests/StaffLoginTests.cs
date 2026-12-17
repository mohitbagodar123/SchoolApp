using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using School.Identity.Application.Commands;
using School.Identity.Application.Common;
using School.Identity.Domain.Entities;
using School.Identity.Infrastructure.Persistence;
using School.Identity.Infrastructure.Services;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;
using Xunit;

namespace School.Identity.Tests;

public class StaffLoginTests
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
    public async Task StaffLogin_WithCorrectPassword_ShouldSucceed()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        var hasher = new PasswordHasher();
        var tokenService = CreateTokenService();
        var handler = new StaffLoginCommandHandler(db, hasher, tokenService, NullLogger<StaffLoginCommandHandler>.Instance);

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = "principal@dps.edu.in",
            PasswordHash = hasher.HashPassword("SecurePassword123!")
        };
        var tenantId = Guid.CreateVersion7();
        var membership = new Membership
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = tenantId,
            Role = MembershipRoles.SchoolAdmin,
            Status = MembershipStatus.Active
        };

        db.Users.Add(user);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();

        // Act
        var result = await handler.HandleAsync(new StaffLoginCommand("principal@dps.edu.in", "SecurePassword123!", "Staff Desktop", "Windows"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().NotBeNullOrWhiteSpace();
        result.Value.RefreshToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task StaffLogin_With5WrongPasswords_ShouldLockAccount()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        var hasher = new PasswordHasher();
        var tokenService = CreateTokenService();
        var handler = new StaffLoginCommandHandler(db, hasher, tokenService, NullLogger<StaffLoginCommandHandler>.Instance);

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = "teacher@dps.edu.in",
            PasswordHash = hasher.HashPassword("RealPassword123!"),
            FailedLoginAttempts = 4 // Already failed 4 times
        };
        var membership = new Membership
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = Guid.CreateVersion7(),
            Role = MembershipRoles.Teacher,
            Status = MembershipStatus.Active
        };

        db.Users.Add(user);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();

        // Act - 5th failed attempt
        var result = await handler.HandleAsync(new StaffLoginCommand("teacher@dps.edu.in", "WrongPassword", "Phone", "Android"));

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ACCOUNT_LOCKED");

        var updatedUser = await db.Users.FindAsync(user.Id);
        updatedUser!.IsLockedOut(DateTimeOffset.UtcNow).Should().BeTrue();
    }

    [Fact]
    public async Task StaffLogin_ShouldBlockAllUsers_IncludingSchoolAdmin_WhenSchoolSuspended()
    {
        using var db = CreateInMemoryDbContext();
        var hasher = new PasswordHasher();
        var tokenService = CreateTokenService();
        var tenantId = Guid.CreateVersion7();
        var tenantService = new SuspendedTenantService(tenantId);

        var handler = new StaffLoginCommandHandler(
            db, hasher, tokenService, NullLogger<StaffLoginCommandHandler>.Instance, tenantService);

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = "principal@suspended.edu",
            PasswordHash = hasher.HashPassword("ValidPass123!"),
        };
        var membership = new Membership
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = tenantId,
            Role = MembershipRoles.SchoolAdmin,
            Status = MembershipStatus.Active,
        };
        db.Users.Add(user);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();

        var result = await handler.HandleAsync(new StaffLoginCommand("principal@suspended.edu", "ValidPass123!", "Office", "Windows"));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("TENANT_SUSPENDED");
    }

    private sealed class SuspendedTenantService(Guid suspendedTenantId) : ITenantService
    {
        public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult(tenantId != suspendedTenantId);
        public Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult<SchoolDto?>(null);
        public Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken cancellationToken = default) => Task.FromResult<List<SchoolDto>>([]);
        public Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
