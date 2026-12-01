using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using School.Academics.Application.Commands;
using School.Academics.Application.Queries;
using School.Academics.Contracts.DTOs;
using School.Academics.Contracts.Events;
using Xunit;

namespace School.Academics.Tests;

public class HomeworkTests
{
    [Fact]
    public async Task PublishGetAndTrackHomeworkCompletion_ShouldSucceed()
    {
        // Arrange (HW-001, HW-003, HW-004)
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var teacher = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var outbox = new TestOutboxWriter();

        var sectionId = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();
        var assignedDate = new DateOnly(2026, 11, 10);
        var dueDate = new DateOnly(2026, 11, 12);

        var publishHandler = new PublishHomeworkCommandHandler(
            db, tenantContext, teacher, outbox, NullLogger<PublishHomeworkCommandHandler>.Instance);

        // Act 1: Publish homework
        var publishResult = await publishHandler.HandleAsync(new PublishHomeworkCommand(
            sectionId,
            subjectId,
            "Mathematics",
            "Quadratic Equations Ex 4.2",
            "Solve questions 1 to 10 in your fair notebook.",
            assignedDate,
            dueDate));

        // Assert publish + outbox event (HW-003)
        publishResult.IsSuccess.Should().BeTrue();
        publishResult.Value.Title.Should().Be("Quadratic Equations Ex 4.2");
        outbox.EnqueuedEvents.Should().ContainSingle(e => e.Event is HomeworkPublishedEvent && e.Queue == "messaging");

        // Act 2: Query homework for section
        var getHandler = new GetHomeworkQueryHandler(db, tenantContext);
        var listResult = await getHandler.HandleAsync(new GetHomeworkQuery(sectionId));
        listResult.IsSuccess.Should().BeTrue();
        listResult.Value.Should().ContainSingle();

        // Act 3: Mark completion status (HW-004)
        var completionHandler = new MarkHomeworkCompletionCommandHandler(db, tenantContext, teacher);
        var markResult = await completionHandler.HandleAsync(new MarkHomeworkCompletionCommand(
            publishResult.Value.Id,
            [new HomeworkCompletionItemDto(studentId, true)]));

        markResult.IsSuccess.Should().BeTrue();
        markResult.Value.Completions.Should().ContainSingle(c => c.StudentId == studentId && c.IsCompleted);

        // Act 4: Daily batch diary digest (HW-003)
        var digestHandler = new DispatchHomeworkDiaryDigestCommandHandler(db, tenantContext, outbox);
        var digestResult = await digestHandler.HandleAsync(new DispatchHomeworkDiaryDigestCommand(assignedDate));
        digestResult.IsSuccess.Should().BeTrue();
        digestResult.Value.Should().Be(1);
        outbox.EnqueuedEvents.Should().ContainSingle(e => e.Event is DailyHomeworkDiaryDigestEvent);
    }
}
