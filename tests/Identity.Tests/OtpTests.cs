using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using School.Identity.Application.Commands;
using School.Identity.Application.Common;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;
using School.Identity.Infrastructure.Persistence;
using Xunit;

namespace School.Identity.Tests;

public class OtpTests
{
    private static IdentityDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new IdentityDbContext(options);
    }

    [Fact]
    public async Task RequestOtp_FirstCall_ShouldSucceedAndCreateChallengeForRegisteredUser()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        db.Users.Add(new School.Identity.Domain.Entities.User
        {
            Id = Guid.CreateVersion7(),
            Mobile = "+919876543210",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Otp:SecretKey"] = "test_otp_secret_key"
        }).Build();

        var handler = new RequestOtpCommandHandler(db, config, NullLogger<RequestOtpCommandHandler>.Instance);
        var command = new RequestOtpCommand("+919876543210");

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Success.Should().BeTrue();
        result.Value.CooldownSeconds.Should().Be(60);

        var challenge = await db.OtpChallenges.FirstOrDefaultAsync();
        challenge.Should().NotBeNull();
        challenge!.Attempts.Should().Be(0);
        challenge.VerifiedAt.Should().BeNull();
    }

    [Fact]
    public async Task RequestOtp_WithinCooldownPeriod_ShouldReturnRateLimited()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        db.Users.Add(new School.Identity.Domain.Entities.User
        {
            Id = Guid.CreateVersion7(),
            Mobile = "+919876543210",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Otp:SecretKey"] = "test_otp_secret_key"
        }).Build();

        var handler = new RequestOtpCommandHandler(db, config, NullLogger<RequestOtpCommandHandler>.Instance);
        var command = new RequestOtpCommand("+919876543210");

        // Act - Call twice immediately
        await handler.HandleAsync(command);
        var secondCall = await handler.HandleAsync(command);

        // Assert
        secondCall.IsFailure.Should().BeTrue();
        secondCall.Error.Code.Should().Be("RATE_LIMITED");
    }

    [Fact]
    public async Task RequestOtp_UnregisteredMobile_ShouldReturnGenericSuccessWithoutCreatingChallenge()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Otp:SecretKey"] = "test_otp_secret_key"
        }).Build();

        var handler = new RequestOtpCommandHandler(db, config, NullLogger<RequestOtpCommandHandler>.Instance);

        // Act
        var result = await handler.HandleAsync(new RequestOtpCommand("+919876543211"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Success.Should().BeTrue();
        (await db.OtpChallenges.CountAsync()).Should().Be(0);
    }

    [Fact]
    public void OtpChallenge_WhenExceeding5Attempts_ShouldBeLockedOut()
    {
        // Arrange
        var challenge = new OtpChallenge
        {
            Mobile = "+919876543210",
            OtpHash = "ABCD",
            Salt = "1234",
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
            Attempts = 4
        };

        // Act
        var valid = challenge.Verify("999999", "secret", DateTimeOffset.UtcNow, maxAttempts: 5);

        // Assert
        valid.Should().BeFalse();
        challenge.Attempts.Should().Be(5);
        challenge.IsLockedOut(5).Should().BeTrue();
    }

    [Fact]
    public async Task VerifyOtp_UnregisteredUser_ShouldFailWithoutAutoProvisioning()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        const string secret = "test_otp_secret_key";
        const string salt = "salt1234";
        const string otp = "123456";
        db.OtpChallenges.Add(new OtpChallenge
        {
            Id = Guid.CreateVersion7(),
            Mobile = "+919876543219",
            Salt = salt,
            OtpHash = OtpChallenge.ComputeHash(otp, salt, secret),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Otp:SecretKey"] = secret
        }).Build();

        var handler = new VerifyOtpCommandHandler(
            db,
            new FakeTokenService(),
            config,
            NullLogger<VerifyOtpCommandHandler>.Instance);

        // Act
        var result = await handler.HandleAsync(new VerifyOtpCommand("+919876543219", otp, "Pixel", "Android"));

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("UNAUTHORIZED");
        (await db.Users.CountAsync()).Should().Be(0);
        (await db.Memberships.CountAsync()).Should().Be(0);
    }

    private sealed class FakeTokenService : ITokenService
    {
        public TokenResponse GenerateTokens(User user, Membership membership, DeviceSession deviceSession) =>
            throw new NotSupportedException();

        public string GenerateMfaChallengeToken(Guid userId, string deviceName, string platform) => "mfa-challenge";
        public MfaChallengePayload? ValidateMfaChallengeToken(string token) => null;
        public string HashRefreshToken(string refreshToken) => refreshToken;
        public string GenerateOpaqueRefreshToken() => "opaque";
    }
}
