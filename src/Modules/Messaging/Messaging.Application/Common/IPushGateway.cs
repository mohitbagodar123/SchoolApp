namespace School.Messaging.Application.Common;

public record PushResult(
    bool Success,
    string? ProviderMessageId,
    bool IsUnregistered,
    string? ErrorCode,
    string? ErrorDetail);

public interface IPushGateway
{
    Task<PushResult> SendPushAsync(
        Guid tenantId,
        string deviceToken,
        string title,
        string body,
        Dictionary<string, string>? data = null,
        CancellationToken cancellationToken = default);
}
