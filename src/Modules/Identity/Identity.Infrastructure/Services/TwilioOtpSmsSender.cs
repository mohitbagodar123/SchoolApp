using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using School.Identity.Application.Common;

namespace School.Identity.Infrastructure.Services;

/// <summary>
/// Sends OTP SMS messages using Twilio's REST API when configured under Sms:Twilio.
/// </summary>
public sealed class TwilioOtpSmsSender : IOtpSmsSender
{
    private static readonly HttpClient Http = new();
    private readonly IConfiguration _configuration;
    private readonly ILogger<TwilioOtpSmsSender> _logger;

    public TwilioOtpSmsSender(
        IConfiguration configuration,
        ILogger<TwilioOtpSmsSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendOtpAsync(
        string mobile,
        string otp,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mobile);
        ArgumentException.ThrowIfNullOrWhiteSpace(otp);

        var accountSid = _configuration["Sms:Twilio:AccountSid"];
        var authToken = _configuration["Sms:Twilio:AuthToken"];
        var fromNumber = _configuration["Sms:Twilio:FromNumber"];
        var messagingServiceSid = _configuration["Sms:Twilio:MessagingServiceSid"];

        if (string.IsNullOrWhiteSpace(accountSid) ||
            string.IsNullOrWhiteSpace(authToken) ||
            (string.IsNullOrWhiteSpace(fromNumber) && string.IsNullOrWhiteSpace(messagingServiceSid)))
        {
            var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase))
            {
                var masked = mobile.Length >= 4
                    ? string.Concat(new string('*', mobile.Length - 4), mobile.AsSpan(mobile.Length - 4))
                    : "****";
                _logger.LogInformation("[DEV ONLY] Login OTP for {MaskedMobile}: {Otp}", masked, otp);
            }
            else
            {
                _logger.LogWarning("Twilio SMS is not configured (Sms:Twilio:* missing); skipping live SMS dispatch.");
            }
            return;
        }

        var endpoint = $"https://api.twilio.com/2010-04-01/Accounts/{accountSid.Trim()}/Messages.json";
        var formFields = new List<KeyValuePair<string, string>>
        {
            new("To", mobile),
            new("Body", $"Your Vidyalaya login OTP is {otp}. Valid for 5 minutes.")
        };

        if (!string.IsNullOrWhiteSpace(messagingServiceSid))
        {
            formFields.Add(new("MessagingServiceSid", messagingServiceSid.Trim()));
        }
        else
        {
            formFields.Add(new("From", fromNumber!.Trim()));
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new FormUrlEncodedContent(formFields)
        };

        var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{accountSid.Trim()}:{authToken.Trim()}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        try
        {
            using var response = await Http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Twilio OTP SMS dispatched successfully (Status={StatusCode}).", (int)response.StatusCode);
            }
            else
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                _logger.LogError(
                    "Twilio OTP SMS dispatch failed with HTTP {StatusCode}: {ErrorBody}",
                    (int)response.StatusCode,
                    errorBody);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Unexpected error while dispatching OTP SMS via Twilio.");
        }
    }
}
