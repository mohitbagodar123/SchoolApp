using System.Collections.Concurrent;
using System.Text.Json;
using School.SharedKernel.Primitives;

namespace School.SharedKernel.CQRS.Idempotency;

public class InMemoryIdempotencyStore : IIdempotencyStore
{
    private readonly ConcurrentDictionary<string, (string SerializedResult, DateTimeOffset ExpiresAt)> _cache = new();

    public Task<Result<TResult>?> GetAsync<TResult>(string key, CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(key, out var entry))
        {
            if (entry.ExpiresAt > DateTimeOffset.UtcNow)
            {
                var deserialized = JsonSerializer.Deserialize<StoredResult<TResult>>(entry.SerializedResult);
                if (deserialized is not null)
                {
                    var res = deserialized.IsSuccess
                        ? Result<TResult>.Success(deserialized.Value!)
                        : Result<TResult>.Failure(new Error(deserialized.ErrorCode ?? "Error", deserialized.ErrorMessage ?? string.Empty));
                    return Task.FromResult<Result<TResult>?>(res);
                }
            }
            else
            {
                _cache.TryRemove(key, out _);
            }
        }

        return Task.FromResult<Result<TResult>?>(null);
    }

    public Task SaveAsync<TResult>(string key, Result<TResult> result, TimeSpan? ttl = null, CancellationToken cancellationToken = default)
    {
        var duration = ttl ?? TimeSpan.FromHours(24);
        var payload = new StoredResult<TResult>
        {
            IsSuccess = result.IsSuccess,
            Value = result.IsSuccess ? result.Value : default,
            ErrorCode = result.IsFailure ? result.Error.Code : null,
            ErrorMessage = result.IsFailure ? result.Error.Description : null
        };

        var serialized = JsonSerializer.Serialize(payload);
        _cache[key] = (serialized, DateTimeOffset.UtcNow.Add(duration));

        return Task.CompletedTask;
    }

    private sealed class StoredResult<T>
    {
        public bool IsSuccess { get; set; }
        public T? Value { get; set; }
        public string? ErrorCode { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
