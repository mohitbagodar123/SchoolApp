using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using School.Identity.Application.Common;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Commands;

public record VerifyOtpCommand(
    string Mobile,
    string Otp,
    string DeviceName,
    string Platform) : ICommand<TokenResponse>;

public class VerifyOtpCommandValidator : AbstractValidator<VerifyOtpCommand>
{
    public VerifyOtpCommandValidator()
    {
        RuleFor(x => x.Mobile).NotEmpty();
        RuleFor(x => x.Otp).Length(6).Matches(@"^\d{6}$").WithMessage("OTP must be 6 digits.");
        RuleFor(x => x.Platform).NotEmpty();
    }
}

public class VerifyOtpCommandHandler : ICommandHandler<VerifyOtpCommand, TokenResponse>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<VerifyOtpCommandHandler> _logger;

    public VerifyOtpCommandHandler(
        IIdentityDbContext dbContext,
        ITokenService tokenService,
        IConfiguration configuration,
        ILogger<VerifyOtpCommandHandler> logger)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Result<TokenResponse>> HandleAsync(VerifyOtpCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var standardizedMobile = StandardizeMobile(command.Mobile);
        var now = DateTimeOffset.UtcNow;
        var secretKey = _configuration["Otp:SecretKey"] ?? "vidyalaya_otp_secure_hmac_key_2026";

        var challenge = await _dbContext.OtpChallenges
            .Where(x => x.Mobile == standardizedMobile && x.VerifiedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (challenge is null)
        {
            return Result<TokenResponse>.Failure(Error.NotFound("OTP_NOT_FOUND", "No active OTP challenge found. Please request a new OTP."));
        }

        if (challenge.IsExpired(now))
        {
            return Result<TokenResponse>.Failure(Error.Validation("OTP_EXPIRED", "The OTP has expired. Please request a new OTP."));
        }

        if (challenge.IsLockedOut(maxAttempts: 5))
        {
            return Result<TokenResponse>.Failure(Error.Conflict("OTP_LOCKED", "Maximum verification attempts exceeded. Please request a new OTP."));
        }

        var isValid = challenge.Verify(command.Otp, secretKey, now, maxAttempts: 5);
        if (!isValid)
        {
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            var remaining = 5 - challenge.Attempts;
            return Result<TokenResponse>.Failure(Error.Validation("OTP_INVALID", $"Invalid OTP. {remaining} attempts remaining."));
        }

        // OTP is valid. Resolve User
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Mobile == standardizedMobile, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            user = new User
            {
                Id = Guid.CreateVersion7(),
                Mobile = standardizedMobile,
                PermissionVersion = 1,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Users.Add(user);
        }

        // Resolve default or first active Membership
        var membership = await _dbContext.Memberships
            .Where(x => x.UserId == user.Id && x.Status == MembershipStatus.Active)
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        // If no membership exists yet, create default Parent role scoped to a temporary tenant or placeholder
        if (membership is null)
        {
            membership = new Membership
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                TenantId = Guid.Parse("01918342-1234-7000-8000-000000000001"), // Default pilot school
                Role = MembershipRoles.Parent,
                Status = MembershipStatus.Active,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.Memberships.Add(membership);
        }

        // Create Device Session with hashed refresh token
        var opaqueRefreshToken = _tokenService.GenerateOpaqueRefreshToken();
        var refreshTokenHash = _tokenService.HashRefreshToken(opaqueRefreshToken);
        var isMobile = string.Equals(command.Platform, "Android", StringComparison.OrdinalIgnoreCase);
        var refreshDays = isMobile ? 90 : 30; // 90 days mobile, 30 days desktop

        var deviceSession = new DeviceSession
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = membership.TenantId,
            DeviceName = command.DeviceName,
            Platform = command.Platform,
            RefreshTokenHash = refreshTokenHash,
            FamilyId = Guid.CreateVersion7(),
            ExpiresAt = now.AddDays(refreshDays),
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.DeviceSessions.Add(deviceSession);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        // Issue tokens
        var tokens = _tokenService.GenerateTokens(user, membership, deviceSession);
        var finalResponse = new TokenResponse(
            AccessToken: tokens.AccessToken,
            RefreshToken: opaqueRefreshToken,
            ExpiresInSeconds: tokens.ExpiresInSeconds);

        _logger.LogInformation("User {UserId} successfully authenticated via OTP on {Platform}", user.Id, command.Platform);

        return Result<TokenResponse>.Success(finalResponse);
    }

    private static string StandardizeMobile(string mobile)
    {
        var digits = new string(mobile.Where(char.IsDigit).ToArray());
        if (digits.Length == 10) return "+91" + digits;
        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal)) return "+" + digits;
        return mobile.Trim();
    }
}
