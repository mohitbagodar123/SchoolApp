using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Application.Common;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Commands;

public record ParentLoginCommand(
    string Mobile,
    string Pin,
    string DeviceName,
    string Platform) : ICommand<TokenResponse>;

public class ParentLoginCommandValidator : AbstractValidator<ParentLoginCommand>
{
    public ParentLoginCommandValidator()
    {
        RuleFor(x => x.Mobile).NotEmpty();
        RuleFor(x => x.Pin).NotEmpty().Matches(@"^\d{6}$").WithMessage("PIN must be 6 digits.");
        RuleFor(x => x.Platform).NotEmpty();
    }
}

/// <summary>
/// Authenticates a parent/guardian using their registered mobile number and 6-digit onboarding PIN.
/// </summary>
public class ParentLoginCommandHandler : ICommandHandler<ParentLoginCommand, TokenResponse>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly ILogger<ParentLoginCommandHandler> _logger;

    public ParentLoginCommandHandler(
        IIdentityDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        ILogger<ParentLoginCommandHandler> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<Result<TokenResponse>> HandleAsync(ParentLoginCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var mobileCandidates = MobileNumberNormalizer.GetMatchCandidates(command.Mobile);
        var now = DateTimeOffset.UtcNow;

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(x => mobileCandidates.Contains(x.Mobile), cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("INVALID_CREDENTIALS", "Invalid mobile number or PIN."));
        }

        if (user.IsLockedOut(now))
        {
            var remainingLockout = Math.Max(1, (int)(user.LockoutEnd!.Value - now).TotalMinutes);
            return Result<TokenResponse>.Failure(
                Error.Conflict("ACCOUNT_LOCKED", $"Account is locked due to too many failed attempts. Try again in {remainingLockout} minutes."));
        }

        if (string.IsNullOrEmpty(user.PasswordHash) || !_passwordHasher.VerifyPassword(command.Pin, user.PasswordHash))
        {
            const int maxAttempts = 5;
            const int lockoutMinutes = 15;
            user.RecordFailedLogin(now, maxAttempts, lockoutMinutes);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            if (user.IsLockedOut(now))
            {
                return Result<TokenResponse>.Failure(
                    Error.Conflict("ACCOUNT_LOCKED", $"Account locked due to {maxAttempts} consecutive failed login attempts."));
            }

            return Result<TokenResponse>.Failure(Error.Unauthorized("INVALID_CREDENTIALS", "Invalid mobile number or PIN."));
        }

        user.ResetFailedLogins();

        var membership = await _dbContext.Memberships
            .Where(x => x.UserId == user.Id && x.Status == MembershipStatus.Active)
            .OrderByDescending(x => x.Role == MembershipRoles.Parent)
            .ThenBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (membership is null)
        {
            return Result<TokenResponse>.Failure(
                Error.Forbidden("NO_ACTIVE_MEMBERSHIP", "No active school membership assigned to this account."));
        }

        var opaqueRefreshToken = _tokenService.GenerateOpaqueRefreshToken();
        var refreshTokenHash = _tokenService.HashRefreshToken(opaqueRefreshToken);
        var isMobile = string.Equals(command.Platform, "Android", StringComparison.OrdinalIgnoreCase);
        var refreshDays = isMobile ? 90 : 30;

        var deviceSession = new DeviceSession
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = membership.TenantId,
            DeviceName = string.IsNullOrWhiteSpace(command.DeviceName) ? $"{command.Platform} Device" : command.DeviceName,
            Platform = command.Platform,
            RefreshTokenHash = refreshTokenHash,
            FamilyId = Guid.CreateVersion7(),
            ExpiresAt = now.AddDays(refreshDays),
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.DeviceSessions.Add(deviceSession);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var tokens = _tokenService.GenerateTokens(user, membership, deviceSession);
        var response = new TokenResponse(
            AccessToken: tokens.AccessToken,
            RefreshToken: opaqueRefreshToken,
            ExpiresInSeconds: tokens.ExpiresInSeconds,
            MustChangePassword: user.MustChangePassword);

        _logger.LogInformation("Parent user {UserId} logged in with PIN on {Platform}", user.Id, command.Platform);

        return Result<TokenResponse>.Success(response);
    }
}
