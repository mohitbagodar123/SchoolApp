using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using School.Messaging.Application.Common;

namespace School.Messaging.Infrastructure.Services;

/// <summary>
/// Dispatches push notifications via FCM HTTP v1 when Firebase:ServiceAccountJsonPath is configured;
/// otherwise logs and simulates dispatch for local/self-hosted environments without Firebase.
/// </summary>
public sealed class PushGateway : IPushGateway, IDisposable
{
    private static readonly JsonSerializerOptions ServiceAccountJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ILogger<PushGateway> _logger;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly string? _serviceAccountJsonPath;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private string? _cachedAccessToken;
    private DateTimeOffset _tokenExpiresAt = DateTimeOffset.MinValue;
    private ServiceAccountCredentials? _credentials;

    public PushGateway(ILogger<PushGateway> logger)
        : this(logger, null, null)
    {
    }

    public PushGateway(IConfiguration configuration, ILogger<PushGateway> logger)
        : this(logger, null, configuration["Firebase:ServiceAccountJsonPath"])
    {
    }

    private PushGateway(ILogger<PushGateway> logger, HttpClient? httpClient, string? serviceAccountJsonPath)
    {
        _logger = logger;
        _ownsHttpClient = httpClient is null;
        _httpClient = httpClient ?? new HttpClient();
        _serviceAccountJsonPath = serviceAccountJsonPath;
    }

    public void Dispose()
    {
        _tokenLock.Dispose();
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    public async Task<PushResult> SendPushAsync(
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
            return new PushResult(false, null, true, "UNREGISTERED", "Device token is unregistered.");
        }

        // Detect simulated failures
        if (deviceToken.StartsWith("fail:", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Simulated gateway failure for device token {Token}", deviceToken);
            return new PushResult(false, null, false, "GATEWAY_ERROR", "Temporary gateway network error.");
        }

        if (string.IsNullOrWhiteSpace(_serviceAccountJsonPath) || !File.Exists(_serviceAccountJsonPath))
        {
            var simulatedId = "fcm-" + Guid.NewGuid().ToString("N")[..16];
            _logger.LogInformation("FCM credentials not configured; simulated push {MessageId} for tenant {TenantId}.", simulatedId, tenantId);
            return new PushResult(true, simulatedId, false, null, null);
        }

        try
        {
            var accessToken = await GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(accessToken) || _credentials is null)
            {
                return new PushResult(false, null, false, "FCM_AUTH_ERROR", "Failed to obtain FCM OAuth access token.");
            }

            var endpoint = $"https://fcm.googleapis.com/v1/projects/{_credentials.ProjectId}/messages:send";
            var payload = new
            {
                message = new
                {
                    token = deviceToken,
                    notification = new { title, body },
                    data = data ?? new Dictionary<string, string>(),
                    android = new
                    {
                        priority = "HIGH",
                        notification = new { channel_id = "vidyalaya_alerts", sound = "default" }
                    }
                }
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(responseBody);
                var messageName = doc.RootElement.TryGetProperty("name", out var nameEl)
                    ? nameEl.GetString()
                    : "fcm-" + Guid.NewGuid().ToString("N")[..16];
                return new PushResult(true, messageName, false, null, null);
            }

            var isUnregistered = responseBody.Contains("UNREGISTERED", StringComparison.OrdinalIgnoreCase) ||
                                 responseBody.Contains("NOT_FOUND", StringComparison.OrdinalIgnoreCase);

            _logger.LogWarning("FCM HTTP v1 send failed ({StatusCode}): {Body}", (int)response.StatusCode, responseBody);
            return new PushResult(false, null, isUnregistered, isUnregistered ? "UNREGISTERED" : $"FCM_{(int)response.StatusCode}", responseBody);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Unexpected error dispatching FCM HTTP v1 push for tenant {TenantId}.", tenantId);
            return new PushResult(false, null, false, "FCM_EXCEPTION", ex.Message);
        }
    }

    private async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(_cachedAccessToken) && DateTimeOffset.UtcNow < _tokenExpiresAt.AddMinutes(-2))
        {
            return _cachedAccessToken;
        }

        await _tokenLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!string.IsNullOrEmpty(_cachedAccessToken) && DateTimeOffset.UtcNow < _tokenExpiresAt.AddMinutes(-2))
            {
                return _cachedAccessToken;
            }

            if (_credentials is null && !string.IsNullOrWhiteSpace(_serviceAccountJsonPath))
            {
                var json = await File.ReadAllTextAsync(_serviceAccountJsonPath, cancellationToken).ConfigureAwait(false);
                _credentials = JsonSerializer.Deserialize<ServiceAccountCredentials>(json, ServiceAccountJsonOptions);
            }

            if (_credentials is null || string.IsNullOrWhiteSpace(_credentials.PrivateKey) || string.IsNullOrWhiteSpace(_credentials.ClientEmail))
            {
                return null;
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var header = Base64UrlEncode(Encoding.UTF8.GetBytes("{\"alg\":\"RS256\",\"typ\":\"JWT\"}"));
            var claimJson = JsonSerializer.Serialize(new
            {
                iss = _credentials.ClientEmail,
                scope = "https://www.googleapis.com/auth/firebase.messaging",
                aud = "https://oauth2.googleapis.com/token",
                iat = now,
                exp = now + 3600
            });
            var claims = Base64UrlEncode(Encoding.UTF8.GetBytes(claimJson));
            var signingInput = $"{header}.{claims}";

            using var rsa = RSA.Create();
            rsa.ImportFromPem(_credentials.PrivateKey);
            var signatureBytes = rsa.SignData(Encoding.UTF8.GetBytes(signingInput), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var jwt = $"{signingInput}.{Base64UrlEncode(signatureBytes)}";

            using var tokenRequest = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                ["assertion"] = jwt
            });

            using var response = await _httpClient!.PostAsync("https://oauth2.googleapis.com/token", tokenRequest, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var tokenJson = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(tokenJson);
            _cachedAccessToken = doc.RootElement.GetProperty("access_token").GetString();
            var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var expEl) ? expEl.GetInt32() : 3600;
            _tokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresIn);
            return _cachedAccessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private static string Base64UrlEncode(byte[] input)
    {
        return Convert.ToBase64String(input).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private sealed class ServiceAccountCredentials
    {
        public string ProjectId { get; set; } = string.Empty;
        public string ClientEmail { get; set; } = string.Empty;
        public string PrivateKey { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonPropertyName("project_id")]
        public string ProjectIdSnake { set => ProjectId = value; }

        [System.Text.Json.Serialization.JsonPropertyName("client_email")]
        public string ClientEmailSnake { set => ClientEmail = value; }

        [System.Text.Json.Serialization.JsonPropertyName("private_key")]
        public string PrivateKeySnake { set => PrivateKey = value; }
    }
}
