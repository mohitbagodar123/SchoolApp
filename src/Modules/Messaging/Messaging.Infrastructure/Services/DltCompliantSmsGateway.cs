using Microsoft.Extensions.Logging;
using School.Messaging.Application.Common;

namespace School.Messaging.Infrastructure.Services;

public class DltCompliantSmsGateway : ISmsGateway
{
    private readonly ILogger<DltCompliantSmsGateway> _logger;

    public DltCompliantSmsGateway(ILogger<DltCompliantSmsGateway> logger)
    {
        _logger = logger;
    }

    public Task<SmsResult> SendSmsAsync(
        Guid tenantId,
        string destinationNumber,
        string dltTemplateId,
        string dltPrincipalEntityId,
        string dltHeaderId,
        string messageText,
        CancellationToken cancellationToken = default)
    {
        // COM-007: Mandatory DLT parameter validation
        if (string.IsNullOrWhiteSpace(dltTemplateId))
        {
            return Task.FromResult(new SmsResult(false, null, "DLT_TEMPLATE_MISSING", "DLT Template ID is mandatory for commercial SMS in India."));
        }

        if (string.IsNullOrWhiteSpace(dltPrincipalEntityId))
        {
            return Task.FromResult(new SmsResult(false, null, "DLT_PE_MISSING", "DLT Principal Entity ID is mandatory."));
        }

        if (string.IsNullOrWhiteSpace(dltHeaderId))
        {
            return Task.FromResult(new SmsResult(false, null, "DLT_HEADER_MISSING", "DLT Header/Sender ID is mandatory."));
        }

        if (string.IsNullOrWhiteSpace(destinationNumber))
        {
            return Task.FromResult(new SmsResult(false, null, "INVALID_DESTINATION", "Destination number cannot be empty."));
        }

        // Detect simulated failure
        if (destinationNumber.Contains("0000000000", StringComparison.Ordinal))
        {
            return Task.FromResult(new SmsResult(false, null, "OPERATOR_REJECTED", "Simulated operator rejection."));
        }

        var providerMessageId = "SMS-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        var maskedDest = destinationNumber.Length >= 4
            ? string.Concat(new string('*', destinationNumber.Length - 4), destinationNumber.AsSpan(destinationNumber.Length - 4))
            : "****";
        _logger.LogInformation("DLT SMS Dispatched: ProviderMsgId={MsgId}, Header={Header}, TemplateId={TmplId}, Destination={MaskedDest}",
            providerMessageId, dltHeaderId, dltTemplateId, maskedDest);

        return Task.FromResult(new SmsResult(true, providerMessageId, null, null));
    }
}
