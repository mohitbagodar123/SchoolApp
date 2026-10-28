using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using School.Identity.Application.Commands;
using School.Identity.Domain.Entities;
using School.Identity.Infrastructure.Persistence;
using School.SharedKernel.Outbox;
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
    public async Task RequestOtp_FirstCall_ShouldSucceedAndEnqueueSms()
    {
        // Arrange
        var db = CreateInMemoryDbContext();
        var outbox = new FakeOutboxWriter();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Otp:SecretKey"] = "test_otp_secret_key"
        }).Build();

        var handler = new RequestOtpCommandHandler(db, outbox, config, NullLogger<RequestOtpCommandHandler>.Instance);
        var command = new RequestOtpCommand("+919876543210");

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Success.Should().BeTrue();
        result.Value.CooldownSeconds.Should().Be(60);
        outbox.EnqueuedMessages.Should().HaveCount(1);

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
        var outbox = new FakeOutboxWriter();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Otp:SecretKey"] = "test_otp_secret_key"
        }).Build();

        var handler = new RequestOtpCommandHandler(db, outbox, config, NullLogger<RequestOtpCommandHandler>.Instance);
        var command = new RequestOtpCommand("+919876543210");

        // Act - Call twice immediately
        await handler.HandleAsync(command);
        var secondCall = await handler.HandleAsync(command);

        // Assert
        secondCall.IsFailure.Should().BeTrue();
        secondCall.Error.Code.Should().Be("RATE_LIMITED");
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

    private sealed class FakeOutboxWriter : IOutboxWriter
    {
        public List<object> EnqueuedMessages { get; } = [];

        public Task EnqueueAsync<TEvent>(TEvent domainEvent, Guid? tenantId = null, string queue = "default", CancellationToken cancellationToken = default) where TEvent : class
        {
            EnqueuedMessages.Add(domainEvent);
            return Task.CompletedTask;
        }

        public Task EnqueueMessageAsync(OutboxMessage message, CancellationToken cancellationToken = default)
        {
            EnqueuedMessages.Add(message);
            return Task.CompletedTask;
        }
    }
}
