using System.Diagnostics;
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

        var task = (Task<Result<TResult>>)handleMethod.Invoke(handler, [query, cancellationToken])!;
        var result = await task.ConfigureAwait(false);

        stopwatch.Stop();
        _logger.LogInformation("Executed query {QueryName} in {ElapsedMs}ms. Success: {IsSuccess}",
            queryName, stopwatch.ElapsedMilliseconds, result.IsSuccess);

        return result;
    }
}
