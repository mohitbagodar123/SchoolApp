using System.Security.Cryptography;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using School.Identity.Application.Common;
using School.Identity.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Commands;

public record RequestOtpCommand(string Mobile, string? IpAddress = null) : ICommand<RequestOtpResult>;

public record RequestOtpResult(bool Success, string Message, int CooldownSeconds);

public class RequestOtpCommandValidator : AbstractValidator<RequestOtpCommand>
{
    public RequestOtpCommandValidator()
    {
        RuleFor(x => x.Mobile)
            .NotEmpty().WithMessage("Mobile number is required.")
            .Matches(@"^(\+91)?[6-9]\d{9}$").WithMessage("Valid 10-digit Indian mobile number (+91) is required.");
    }
}

public class RequestOtpCommandHandler : ICommandHandler<RequestOtpCommand, RequestOtpResult>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<RequestOtpCommandHandler> _logger;
    private readonly IOtpSmsSender? _otpSmsSender;

    public RequestOtpCommandHandler(
        IIdentityDbContext dbContext,
        IConfiguration configuration,
        ILogger<RequestOtpCommandHandler> logger,
        IOtpSmsSender? otpSmsSender = null)
    {
        _dbContext = dbContext;
        _configuration = configuration;
        _logger = logger;
        _otpSmsSender = otpSmsSender;
    }

    public async Task<Result<RequestOtpResult>> HandleAsync(RequestOtpCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var standardizedMobile = StandardizeMobile(command.Mobile);
        var now = DateTimeOffset.UtcNow;
        var fifteenMinutesAgo = now.AddMinutes(-15);

        // Prevent SMS pumping / toll fraud by requiring a registered account while returning a generic response
        var user = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Mobile == standardizedMobile, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<RequestOtpResult>.Success(new RequestOtpResult(
                Success: true,
                Message: "If this mobile number is registered, an OTP has been sent via SMS.",
                CooldownSeconds: 60));
        }

        // AUTH-003 Rate limiting: 3 per mobile per 15 min, 60s cooldown
        var recentChallenges = await _dbContext.OtpChallenges
            .Where(x => x.Mobile == standardizedMobile && x.CreatedAt >= fifteenMinutesAgo)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (recentChallenges.Count > 0)
        {
            var latest = recentChallenges[0];
            var elapsedSeconds = (now - latest.CreatedAt).TotalSeconds;
            if (elapsedSeconds < 60)
            {
                var remainingCooldown = (int)(60 - elapsedSeconds);
                return Result<RequestOtpResult>.Failure(
                    Error.Conflict("RATE_LIMITED", $"Please wait {remainingCooldown} seconds before requesting a new OTP."));
            }

            if (recentChallenges.Count >= 3)
            {
                return Result<RequestOtpResult>.Failure(
                    Error.Conflict("RATE_LIMITED", "Maximum OTP requests exceeded. Please try again after 15 minutes."));
            }
        }

        // Generate cryptographically secure 6-digit OTP
        var secretKey = _configuration["Otp:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException("Otp:SecretKey must be configured.");
        }

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var otpHash = OtpChallenge.ComputeHash(otp, salt, secretKey);

        var challenge = new OtpChallenge
        {
            Id = Guid.CreateVersion7(),
            Mobile = standardizedMobile,
            OtpHash = otpHash,
            Salt = salt,
            Attempts = 0,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(5),
            IpAddress = command.IpAddress ?? string.Empty
        };

        _dbContext.OtpChallenges.Add(challenge);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        // Mask mobile in logs per AUTH-002
        var maskedMobile = MaskMobile(standardizedMobile);
        _logger.LogInformation("Issued 6-digit OTP challenge for {MaskedMobile}. Expires in 5 minutes.", maskedMobile);

        if (_otpSmsSender is not null)
        {
            await _otpSmsSender.SendOtpAsync(standardizedMobile, otp, challenge.ExpiresAt, cancellationToken).ConfigureAwait(false);
        }

        // AUTH-003: Generic response shape for all requests
        return Result<RequestOtpResult>.Success(new RequestOtpResult(
            Success: true,
            Message: "If this mobile number is registered, an OTP has been sent via SMS.",
            CooldownSeconds: 60));
    }

    private static string StandardizeMobile(string mobile)
    {
        var digits = new string(mobile.Where(char.IsDigit).ToArray());
        if (digits.Length == 10)
        {
            return "+91" + digits;
        }
        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal))
        {
            return "+" + digits;
        }
        return mobile.Trim();
    }

    private static string MaskMobile(string mobile)
    {
        if (mobile.Length < 6) return "***";
        return string.Concat(mobile.AsSpan(0, mobile.Length - 4), "****");
    }
}
