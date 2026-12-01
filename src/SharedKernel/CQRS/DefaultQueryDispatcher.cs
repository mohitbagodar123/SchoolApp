using System.Diagnostics;
using System.Reflection;
using System.Runtime.ExceptionServices;
using FluentValidation;
using Microsoft.Extensions.Logging;
using School.SharedKernel.Primitives;

namespace School.SharedKernel.CQRS;

public class DefaultQueryDispatcher : IQueryDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DefaultQueryDispatcher> _logger;

    public DefaultQueryDispatcher(IServiceProvider serviceProvider, ILogger<DefaultQueryDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<Result<TResult>> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var queryType = query.GetType();
        var queryName = queryType.Name;
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Executing query {QueryName}", queryName);

        var validatorType = typeof(IValidator<>).MakeGenericType(queryType);
        if (_serviceProvider.GetService(validatorType) is IValidator validator)
        {
            var context = new ValidationContext<object>(query);
            var validationResult = await validator.ValidateAsync(context, cancellationToken).ConfigureAwait(false);
            if (!validationResult.IsValid)
            {
                var firstError = validationResult.Errors[0];
                _logger.LogWarning("Validation failed for {QueryName}: {ErrorMessage}", queryName, firstError.ErrorMessage);
                return Result<TResult>.Failure(Error.Validation(firstError.ErrorCode ?? "Validation.Failed", firstError.ErrorMessage));
            }
        }

        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(queryType, typeof(TResult));
        var handler = _serviceProvider.GetService(handlerType);

        if (handler is null)
        {
            _logger.LogError("No query handler registered for {QueryName}", queryName);
            return Result<TResult>.Failure(Error.NotFound("Handler.NotFound", $"No query handler registered for {queryName}"));
        }

        var handleMethod = handlerType.GetMethod(nameof(IQueryHandler<IQuery<TResult>, TResult>.HandleAsync));
        if (handleMethod is null)
        {
            throw new InvalidOperationException($"HandleAsync method not found on {handlerType.Name}");
        }

        Result<TResult> result;
        try
        {
            var task = (Task<Result<TResult>>)handleMethod.Invoke(handler, [query, cancellationToken])!;
            result = await task.ConfigureAwait(false);
        }
        catch (TargetInvocationException tie) when (tie.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(tie.InnerException).Throw();
            throw;
        }

        stopwatch.Stop();
        if (result.IsFailure)
        {
            _logger.LogWarning("Query {QueryName} failed in {ElapsedMs}ms. Code={ErrorCode}",
                queryName, stopwatch.ElapsedMilliseconds, result.Error.Code);
        }
        else
        {
            _logger.LogInformation("Executed query {QueryName} in {ElapsedMs}ms.",
                queryName, stopwatch.ElapsedMilliseconds);
        }

        return result;
    }
}
