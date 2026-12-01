namespace School.Identity.Application.Common;

/// <summary>
/// Port for dispatching one-time passwords via an external SMS provider.
/// </summary>
public interface IOtpSmsSender
{
    Task SendOtpAsync(
        string mobile,
        string otp,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}
