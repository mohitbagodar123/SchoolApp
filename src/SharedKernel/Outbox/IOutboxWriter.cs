namespace School.SharedKernel.Outbox;

public interface IOutboxWriter
{
    Task EnqueueAsync<TEvent>(TEvent domainEvent, Guid? tenantId = null, string queue = "default", CancellationToken cancellationToken = default)
        where TEvent : class;

    Task EnqueueMessageAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}
