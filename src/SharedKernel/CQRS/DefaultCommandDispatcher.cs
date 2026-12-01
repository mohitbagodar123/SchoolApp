using System.Diagnostics;
using System.Reflection;
using System.Runtime.ExceptionServices;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using School.SharedKernel.CQRS.Idempotency;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.SharedKernel.CQRS;

public class DefaultCommandDispatcher : ICommandDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DefaultCommandDispatcher> _logger;

    public DefaultCommandDispatcher(IServiceProvider serviceProvider, ILogger<DefaultCommandDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<Result<TResult>> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var commandType = command.GetType();
        var commandName = commandType.Name;
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Handling command {CommandName}", commandName);

        // 1. Validation pipeline step (FluentValidation)
        var validatorType = typeof(IValidator<>).MakeGenericType(commandType);
        if (_serviceProvider.GetService(validatorType) is IValidator validator)
        {
            var context = new ValidationContext<object>(command);
            var validationResult = await validator.ValidateAsync(context, cancellationToken).ConfigureAwait(false);
            if (!validationResult.IsValid)
            {
                var firstError = validationResult.Errors[0];
                _logger.LogWarning("Validation failed for {CommandName}: {ErrorMessage}", commandName, firstError.ErrorMessage);
                return Result<TResult>.Failure(Error.Validation(firstError.ErrorCode ?? "Validation.Failed", firstError.ErrorMessage));
            }
        }

        // 2. Idempotency pipeline step
        IIdempotencyStore? idempotencyStore = null;
        string? idempotencyKey = null;

        if (command is IIdempotentCommand<TResult> idempotentCommand)
        {
            var tenantId = _serviceProvider.GetService<ITenantContext>()?.TenantId;
            var tenantScope = tenantId.HasValue && tenantId.Value != Guid.Empty ? tenantId.Value.ToString() : "global";
            idempotencyKey = $"op:{tenantScope}:{commandType.FullName}:{idempotentCommand.OpId}";
            idempotencyStore = _serviceProvider.GetService<IIdempotencyStore>();

            if (idempotencyStore is not null)
            {
                var cachedResult = await idempotencyStore.GetAsync<TResult>(idempotencyKey, cancellationToken).ConfigureAwait(false);
                if (cachedResult is not null)
                {
                    _logger.LogInformation("Replaying cached result for idempotent command {CommandName} with OpId: {OpId}", commandName, idempotentCommand.OpId);
                    return cachedResult;
                }
            }
        }

        // 3. Resolve and execute Handler
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResult));
        var handler = _serviceProvider.GetService(handlerType);

        if (handler is null)
        {
            _logger.LogError("No handler registered for {CommandName}", commandName);
            return Result<TResult>.Failure(Error.NotFound("Handler.NotFound", $"No command handler registered for {commandName}"));
        }

        var handleMethod = handlerType.GetMethod(nameof(ICommandHandler<ICommand<TResult>, TResult>.HandleAsync));
        if (handleMethod is null)
        {
            throw new InvalidOperationException($"HandleAsync method not found on {handlerType.Name}");
        }

        Result<TResult> result;
        try
        {
            var task = (Task<Result<TResult>>)handleMethod.Invoke(handler, [command, cancellationToken])!;
            result = await task.ConfigureAwait(false);
        }
        catch (TargetInvocationException tie) when (tie.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
            throw;
        }

        // 4. Cache idempotent result if successful
        if (result.IsSuccess && idempotencyStore is not null && idempotencyKey is not null)
        {
            await idempotencyStore.SaveAsync(idempotencyKey, result, TimeSpan.FromHours(24), cancellationToken).ConfigureAwait(false);
        }

        stopwatch.Stop();
        if (result.IsFailure)
        {
            _logger.LogWarning("Command {CommandName} failed in {ElapsedMs}ms. Code={ErrorCode}, Error={ErrorDescription}",
                commandName, stopwatch.ElapsedMilliseconds, result.Error.Code, result.Error.Description);
        }
        else
        {
            _logger.LogInformation("Handled command {CommandName} in {ElapsedMs}ms.",
                commandName, stopwatch.ElapsedMilliseconds);
        }

        return result;
    }
}
