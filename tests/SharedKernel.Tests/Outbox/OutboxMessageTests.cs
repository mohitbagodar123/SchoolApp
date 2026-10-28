using System.Text.Json;
using FluentAssertions;
using School.SharedKernel.Outbox;
using Xunit;

namespace School.SharedKernel.Tests.Outbox;

public class OutboxMessageTests
{
    [Fact]
    public void OutboxMessage_WhenCreated_ShouldHaveValidUuidV7AndTimestamps()
    {
        // Act
        var message = new OutboxMessage
        {
            TenantId = Guid.CreateVersion7(),
            EventType = "AttendanceSubmittedEvent",
            Payload = JsonSerializer.Serialize(new { SectionId = Guid.CreateVersion7(), TotalPresent = 42 }),
            Queue = "critical"
        };

        // Assert
        message.Id.Should().NotBeEmpty();
        message.TenantId.Should().NotBeEmpty();
        message.EventType.Should().Be("AttendanceSubmittedEvent");
        message.Queue.Should().Be("critical");
        message.ProcessedAt.Should().BeNull();
        message.RetryCount.Should().Be(0);
        message.CreatedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
    }
}
