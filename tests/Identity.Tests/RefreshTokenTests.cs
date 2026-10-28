using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using School.Identity.Application.Commands;
using School.Identity.Application.Common;
using School.Identity.Domain.Entities;
using School.Identity.Infrastructure.Persistence;
using School.Identity.Infrastructure.Services;
using Xunit;

namespace School.Identity.Tests;

public class RefreshTokenTests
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
    public async Task RefreshToken_ValidToken_ShouldRotateAndReturnNewTokens()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        var tokenService = CreateTokenService();
        var handler = new RefreshTokenCommandHandler(db, tokenService, NullLogger<RefreshTokenCommandHandler>.Instance);

        var user = new User { Id = Guid.CreateVersion7(), Mobile = "+919876543210" };
        var tenantId = Guid.CreateVersion7();
        var membership = new Membership { Id = Guid.CreateVersion7(), UserId = user.Id, TenantId = tenantId, Role = "Parent" };

        var initialOpaqueToken = tokenService.GenerateOpaqueRefreshToken();
        var tokenHash = tokenService.HashRefreshToken(initialOpaqueToken);

        var session = new DeviceSession
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = tenantId,
            RefreshTokenHash = tokenHash,
            FamilyId = Guid.CreateVersion7(),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
        };

        db.Users.Add(user);
        db.Memberships.Add(membership);
        db.DeviceSessions.Add(session);
        await db.SaveChangesAsync();

        // Act
        var result = await handler.HandleAsync(new RefreshTokenCommand(initialOpaqueToken));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.RefreshToken.Should().NotBe(initialOpaqueToken); // Token rotated!

        var updatedSession = await db.DeviceSessions.FindAsync(session.Id);
        updatedSession.Should().NotBeNull();
        updatedSession!.PreviousRefreshTokenHash.Should().Be(tokenHash);
    }

    [Fact]
    public async Task RefreshToken_WhenReusedOutsideGracePeriod_ShouldRevokeAllSessionsInFamily()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        var tokenService = CreateTokenService();
        var handler = new RefreshTokenCommandHandler(db, tokenService, NullLogger<RefreshTokenCommandHandler>.Instance);

        var user = new User { Id = Guid.CreateVersion7(), Mobile = "+919876543210" };
        var tenantId = Guid.CreateVersion7();
        var familyId = Guid.CreateVersion7();

        var oldOpaqueToken = tokenService.GenerateOpaqueRefreshToken();
        var oldTokenHash = tokenService.HashRefreshToken(oldOpaqueToken);
        var currentOpaqueToken = tokenService.GenerateOpaqueRefreshToken();
        var currentTokenHash = tokenService.HashRefreshToken(currentOpaqueToken);

        // Session was rotated 2 minutes ago (outside the 10-second grace window)
        var session = new DeviceSession
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = tenantId,
            RefreshTokenHash = currentTokenHash,
            PreviousRefreshTokenHash = oldTokenHash,
            FamilyId = familyId,
            RotatedAt = DateTimeOffset.UtcNow.AddMinutes(-2), // 2 minutes ago
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
        };

        db.Users.Add(user);
        db.DeviceSessions.Add(session);
        await db.SaveChangesAsync();

        // Act - Attacker/client attempts to present old already-rotated refresh token
        var result = await handler.HandleAsync(new RefreshTokenCommand(oldOpaqueToken));

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("TOKEN_REUSED");

        var revokedSession = await db.DeviceSessions.FindAsync(session.Id);
        revokedSession!.IsRevoked.Should().BeTrue("All sessions in the family must be revoked upon token reuse");
    }
}
