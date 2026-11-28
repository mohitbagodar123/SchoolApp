using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace School.SharedKernel.Outbox;

public class EfCoreOutboxWriter : IOutboxWriter
{
    private readonly PlatformOutboxDbContext _dbContext;

    public EfCoreOutboxWriter(PlatformOutboxDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task EnqueueAsync<TEvent>(
        TEvent domainEvent,
        Guid? tenantId = null,
        string queue = "default",
        CancellationToken cancellationToken = default)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var eventType = domainEvent.GetType().Name;
        var payload = JsonSerializer.Serialize(domainEvent);

        var message = new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            EventType = eventType,
            Payload = payload,
            Queue = queue,
            CreatedAt = DateTimeOffset.UtcNow,
            RetryCount = 0
        };

        await EnqueueMessageAsync(message, cancellationToken).ConfigureAwait(false);
    }

    public async Task EnqueueMessageAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        await _dbContext.OutboxMessages.AddAsync(message, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
