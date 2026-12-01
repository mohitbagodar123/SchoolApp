using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using School.Messaging.Application.Commands;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;

namespace School.Host.Worker.Workers;

public class OutboxProcessorWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OutboxProcessorWorker> _logger;
    private bool _loggedMissingOutboxTable;

    public OutboxProcessorWorker(IServiceProvider serviceProvider, ILogger<OutboxProcessorWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Vidyalaya Background Worker & Outbox Poller started.");

        var fallbackTimer = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var delayMs = 2000;

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var outboxProcessor = scope.ServiceProvider.GetService<IOutboxProcessor>();

                if (outboxProcessor != null)
                {
                    // Prioritize critical queue (OTP, absence alerts) per COM-005
                    await outboxProcessor.ProcessBatchAsync("critical", 100, stoppingToken);

                    // Then process default & bulk queues
                    await outboxProcessor.ProcessBatchAsync("default", 50, stoppingToken);
                    await outboxProcessor.ProcessBatchAsync("bulk", 20, stoppingToken);

                    _loggedMissingOutboxTable = false;
                }

                // Every 60 seconds (30 iterations of 2s), run SMS fallback check for unacknowledged push deliveries
                fallbackTimer++;
                if (fallbackTimer >= 30)
                {
                    fallbackTimer = 0;
                    var fallbackHandler = scope.ServiceProvider.GetService<ICommandHandler<ProcessSmsFallbackCommand, int>>();
                    if (fallbackHandler != null)
                    {
                        var systemScope = scope.ServiceProvider.GetRequiredService<ISystemScope>();
                        using var sysScope = systemScope.Begin("SMS 3-minute fallback worker");
                        await fallbackHandler.HandleAsync(new ProcessSmsFallbackCommand(), stoppingToken);
                    }
                }
            }
            catch (PostgresException pgEx) when (pgEx.SqlState == PostgresErrorCodes.UndefinedTable)
            {
                if (!_loggedMissingOutboxTable)
                {
                    _loggedMissingOutboxTable = true;
                    _logger.LogWarning(
                        "Database table not initialized yet ({MessageText}). Start Host.Api in Development and call POST /api/v1/dev/init-db to create schemas and tables. Retrying every 10s...",
                        pgEx.MessageText);
                }

                delayMs = 10000;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error in OutboxProcessorWorker loop.");
            }

            // Poll every 2 seconds per ADR-5 (or 10s while waiting for DB init)
            await Task.Delay(delayMs, stoppingToken);
        }
    }
}
