namespace School.Identity.Contracts;

public interface IDeviceTokenRegistry
{
    Task<string?> GetActiveDeviceTokenAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetActiveDeviceTokensAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
        => GetActiveDeviceTokenAsync(tenantId, userId, cancellationToken)
            .ContinueWith<IReadOnlyList<string>>(
                t => string.IsNullOrWhiteSpace(t.Result) ? Array.Empty<string>() : new[] { t.Result },
                cancellationToken,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
    Task InvalidateDeviceTokenAsync(Guid tenantId, string deviceToken, CancellationToken cancellationToken = default);
    Task RegisterDeviceTokenAsync(Guid tenantId, Guid userId, string deviceToken, string platform, CancellationToken cancellationToken = default);
}
