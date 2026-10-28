using School.SharedKernel.Primitives;

namespace School.SharedKernel.CQRS.Idempotency;

public interface IIdempotencyStore
{
    Task<Result<TResult>?> GetAsync<TResult>(string key, CancellationToken cancellationToken = default);

    Task SaveAsync<TResult>(string key, Result<TResult> result, TimeSpan? ttl = null, CancellationToken cancellationToken = default);
}
