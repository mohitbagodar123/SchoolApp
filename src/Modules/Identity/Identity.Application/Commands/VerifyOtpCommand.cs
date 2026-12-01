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
        var secretKey = _configuration["Otp:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException("Otp:SecretKey must be configured.");
        }

        var challenge = await _dbContext.OtpChallenges
            .Where(x => x.Mobile == standardizedMobile && x.VerifiedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (challenge is null)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("OTP_INVALID", "Invalid or expired OTP."));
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
            return Result<TokenResponse>.Failure(Error.Validation("OTP_INVALID", "Invalid or expired OTP."));
        }

        // OTP is valid. Resolve pre-enrolled User & active Membership (fail closed)
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Mobile == standardizedMobile, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("UNAUTHORIZED", "Account is not enrolled in any active school."));
        }

        if (user.IsLockedOut(now))
        {
            return Result<TokenResponse>.Failure(Error.Conflict("ACCOUNT_LOCKED", "Account is temporarily locked. Please try again later."));
        }

        var membership = await _dbContext.Memberships
            .Where(x => x.UserId == user.Id && x.Status == MembershipStatus.Active)
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (membership is null && !user.IsSuperAdmin)
        {
            return Result<TokenResponse>.Failure(Error.Forbidden("NO_ACTIVE_MEMBERSHIP", "No active school membership assigned to this account."));
        }

        membership ??= new Membership
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = Guid.Empty,
            Role = MembershipRoles.SuperAdmin,
            Status = MembershipStatus.Active
        };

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
