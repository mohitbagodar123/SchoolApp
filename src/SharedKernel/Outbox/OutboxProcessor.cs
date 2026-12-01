using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.SharedKernel.MultiTenancy;

namespace School.SharedKernel.Outbox;

public interface IOutboxProcessor
{
    Task<int> ProcessBatchAsync(string queue = "critical", int batchSize = 100, CancellationToken cancellationToken = default);
}

public interface IEventPublisher
{
    Task PublishAsync(string eventType, string payload, Guid? tenantId, CancellationToken cancellationToken = default);
}

public class OutboxProcessor : IOutboxProcessor
{
    private readonly PlatformOutboxDbContext _dbContext;
    private readonly IEventPublisher _eventPublisher;
    private readonly ISystemScope _systemScope;
    private readonly ILogger<OutboxProcessor> _logger;

    public OutboxProcessor(
        PlatformOutboxDbContext dbContext,
        IEventPublisher eventPublisher,
        ISystemScope systemScope,
        ILogger<OutboxProcessor> logger)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;
        _systemScope = systemScope;
        _logger = logger;
    }

    public async Task<int> ProcessBatchAsync(string queue = "critical", int batchSize = 100, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin($"Outbox poller: queue={queue}");

        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        // Fetch unprocessed rows with FOR UPDATE SKIP LOCKED
        var selectSql = @"
            SELECT ""Id"", ""TenantId"", ""EventType"", ""Payload"", ""RetryCount""
            FROM platform.outbox
            WHERE ""ProcessedAt"" IS NULL AND ""Queue"" = @queue
            ORDER BY ""CreatedAt"" ASC
            LIMIT @limit
            FOR UPDATE SKIP LOCKED;";

        var messages = new List<(Guid Id, Guid? TenantId, string EventType, string Payload, int RetryCount)>();

        using (var cmd = connection.CreateCommand())
        {
            cmd.Transaction = transaction;
            cmd.CommandText = selectSql;

            var queueParam = cmd.CreateParameter();
            queueParam.ParameterName = "@queue";
            queueParam.Value = queue;
            cmd.Parameters.Add(queueParam);

            var limitParam = cmd.CreateParameter();
            limitParam.ParameterName = "@limit";
            limitParam.Value = batchSize;
            cmd.Parameters.Add(limitParam);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var id = reader.GetGuid(0);
                Guid? tenantId = reader.IsDBNull(1) ? null : reader.GetGuid(1);
                var eventType = reader.GetString(2);
                var payload = reader.GetString(3);
                var retryCount = reader.GetInt32(4);

                messages.Add((id, tenantId, eventType, payload, retryCount));
            }
        }

        if (messages.Count == 0)
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return 0;
        }

        _logger.LogInformation("Claimed {Count} outbox messages from queue {Queue}", messages.Count, queue);

        foreach (var msg in messages)
        {
            try
            {
                await _eventPublisher.PublishAsync(msg.EventType, msg.Payload, msg.TenantId, cancellationToken).ConfigureAwait(false);

                using var updateCmd = connection.CreateCommand();
                updateCmd.Transaction = transaction;
                updateCmd.CommandText = @"UPDATE platform.outbox SET ""ProcessedAt"" = @now WHERE ""Id"" = @id;";

                var nowParam = updateCmd.CreateParameter();
                nowParam.ParameterName = "@now";
                nowParam.Value = DateTimeOffset.UtcNow;
                updateCmd.Parameters.Add(nowParam);

                var idParam = updateCmd.CreateParameter();
                idParam.ParameterName = "@id";
                idParam.Value = msg.Id;
                updateCmd.Parameters.Add(idParam);

                await updateCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process outbox message {Id} of type {EventType}", msg.Id, msg.EventType);

                using var failCmd = connection.CreateCommand();
                failCmd.Transaction = transaction;
                failCmd.CommandText = @"UPDATE platform.outbox SET ""RetryCount"" = ""RetryCount"" + 1, ""Error"" = @error WHERE ""Id"" = @id;";

                var errParam = failCmd.CreateParameter();
                errParam.ParameterName = "@error";
                errParam.Value = ex.Message.Length > 2048 ? ex.Message[..2048] : ex.Message;
                failCmd.Parameters.Add(errParam);

                var idParam = failCmd.CreateParameter();
                idParam.ParameterName = "@id";
                idParam.Value = msg.Id;
                failCmd.Parameters.Add(idParam);

                await failCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return messages.Count;
    }
}
