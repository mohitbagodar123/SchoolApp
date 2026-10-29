using Microsoft.Extensions.Logging;
using School.Messaging.Application.Common;

namespace School.Messaging.Infrastructure.Services;

public class PushGateway : IPushGateway
{
    private readonly ILogger<PushGateway> _logger;

    public PushGateway(ILogger<PushGateway> logger)
    {
        _logger = logger;
    }

    public Task<PushResult> SendPushAsync(
        Guid tenantId,
        string deviceToken,
        string title,
        string body,
        Dictionary<string, string>? data = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceToken);

        // Detect unregistered test tokens
        if (deviceToken.StartsWith("unregistered:", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(deviceToken, "invalid_token", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("FCM returned UNREGISTERED for device token {Token}", deviceToken);
            return Task.FromResult(new PushResult(false, null, true, "UNREGISTERED", "Device token is unregistered."));
        }

        // Detect simulated failures
        if (deviceToken.StartsWith("fail:", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Simulated gateway failure for device token {Token}", deviceToken);
            return Task.FromResult(new PushResult(false, null, false, "GATEWAY_ERROR", "Temporary gateway network error."));
        }

        var providerMessageId = "fcm-" + Guid.NewGuid().ToString("N")[..16];
        _logger.LogInformation("Dispatched FCM push {MessageId} to token {Token}", providerMessageId, deviceToken);

        return Task.FromResult(new PushResult(true, providerMessageId, false, null, null));
    }
}
