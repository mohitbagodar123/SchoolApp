namespace School.Messaging.Application.Common;

public record SmsResult(
    bool Success,
    string? ProviderMessageId,
    string? ErrorCode,
    string? ErrorDetail);

public interface ISmsGateway
{
    Task<SmsResult> SendSmsAsync(
        Guid tenantId,
        string destinationNumber,
        string dltTemplateId,
        string dltPrincipalEntityId,
        string dltHeaderId,
        string messageText,
        CancellationToken cancellationToken = default);
}
