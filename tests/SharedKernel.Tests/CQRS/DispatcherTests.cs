using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using School.SharedKernel.CQRS;
using School.SharedKernel.CQRS.Idempotency;
using School.SharedKernel.Primitives;
using Xunit;

namespace School.SharedKernel.Tests.CQRS;

public class DispatcherTests
{
    [Fact]
    public async Task SendAsync_WhenCommandIsValid_ShouldInvokeHandlerAndReturnSuccess()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();
        services.AddTransient<ICommandHandler<CreateTestCommand, Guid>, CreateTestCommandHandler>();
        var sp = services.BuildServiceProvider();

        var dispatcher = new DefaultCommandDispatcher(sp, NullLogger<DefaultCommandDispatcher>.Instance);
        var command = new CreateTestCommand(Guid.CreateVersion7(), "Test School");

        // Act
        var result = await dispatcher.SendAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
    }

    [Fact]
    public async Task SendAsync_WhenValidationFails_ShouldReturnValidationErrorWithoutExecutingHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();
        services.AddTransient<ICommandHandler<CreateTestCommand, Guid>, CreateTestCommandHandler>();
        services.AddTransient<IValidator<CreateTestCommand>, CreateTestCommandValidator>();
        var sp = services.BuildServiceProvider();

        var dispatcher = new DefaultCommandDispatcher(sp, NullLogger<DefaultCommandDispatcher>.Instance);
        var invalidCommand = new CreateTestCommand(Guid.CreateVersion7(), ""); // Empty name triggers validation error

        // Act
        var result = await dispatcher.SendAsync(invalidCommand);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Name.Required");
    }

    [Fact]
    public async Task SendAsync_WhenIdempotentCommandExecutedTwice_ShouldReplayResultWithoutCallingHandlerAgain()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();

        var handler = new CountingCommandHandler();
        services.AddSingleton<ICommandHandler<IdempotentTestCommand, int>>(handler);
        var sp = services.BuildServiceProvider();

        var dispatcher = new DefaultCommandDispatcher(sp, NullLogger<DefaultCommandDispatcher>.Instance);
        var opId = Guid.CreateVersion7();
        var command = new IdempotentTestCommand(opId);

        // Act - First Call
        var result1 = await dispatcher.SendAsync(command);

        // Act - Second Call (same OpId)
        var result2 = await dispatcher.SendAsync(command);

        // Assert
        result1.IsSuccess.Should().BeTrue();
        result2.IsSuccess.Should().BeTrue();
        result1.Value.Should().Be(1);
        result2.Value.Should().Be(1); // Cached value replayed
        handler.ExecutionCount.Should().Be(1); // Handler only called once!
    }

    // Test Fixtures
    public record CreateTestCommand(Guid OpId, string Name) : IIdempotentCommand<Guid>;

    public class CreateTestCommandValidator : AbstractValidator<CreateTestCommand>
    {
        public CreateTestCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .WithErrorCode("Name.Required")
                .WithMessage("School name is required.");
        }
    }

    public class CreateTestCommandHandler : ICommandHandler<CreateTestCommand, Guid>
    {
        public Task<Result<Guid>> HandleAsync(CreateTestCommand command, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Result<Guid>.Success(Guid.CreateVersion7()));
        }
    }

    public record IdempotentTestCommand(Guid OpId) : IIdempotentCommand<int>;

    public class CountingCommandHandler : ICommandHandler<IdempotentTestCommand, int>
    {
        public int ExecutionCount { get; private set; }

        public Task<Result<int>> HandleAsync(IdempotentTestCommand command, CancellationToken cancellationToken = default)
        {
            ExecutionCount++;
            return Task.FromResult(Result<int>.Success(ExecutionCount));
        }
    }
}
