using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Application.Common;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Commands;

public record StaffLoginCommand(
    string Email,
    string Password,
    string DeviceName,
    string Platform) : ICommand<TokenResponse>;

public class StaffLoginCommandValidator : AbstractValidator<StaffLoginCommand>
{
    public StaffLoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
        RuleFor(x => x.Platform).NotEmpty();
    }
}

public class StaffLoginCommandHandler : ICommandHandler<StaffLoginCommand, TokenResponse>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly ILogger<StaffLoginCommandHandler> _logger;

    public StaffLoginCommandHandler(
        IIdentityDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        ILogger<StaffLoginCommandHandler> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<Result<TokenResponse>> HandleAsync(StaffLoginCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var now = DateTimeOffset.UtcNow;

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Email == normalizedEmail, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("INVALID_CREDENTIALS", "Invalid email or password."));
        }

        if (user.IsLockedOut(now))
        {
            var remainingLockout = (int)(user.LockoutEnd!.Value - now).TotalMinutes;
            return Result<TokenResponse>.Failure(
                Error.Conflict("ACCOUNT_LOCKED", $"Account is locked due to too many failed attempts. Try again in {remainingLockout} minutes."));
        }

        if (string.IsNullOrEmpty(user.PasswordHash) || !_passwordHasher.VerifyPassword(command.Password, user.PasswordHash))
        {
            user.RecordFailedLogin(now, maxAttempts: 5);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            if (user.IsLockedOut(now))
            {
                return Result<TokenResponse>.Failure(
                    Error.Conflict("ACCOUNT_LOCKED", "Account locked due to 5 consecutive failed login attempts."));
            }

            var remaining = 5 - user.FailedLoginAttempts;
            return Result<TokenResponse>.Failure(
                Error.Unauthorized("INVALID_CREDENTIALS", $"Invalid email or password. {remaining} attempts remaining."));
        }

        // Successful password verification
        user.ResetFailedLogins();

        // Resolve staff membership (SchoolAdmin, Teacher, or SuperAdmin)
        var membership = await _dbContext.Memberships
            .Where(x => x.UserId == user.Id && x.Status == MembershipStatus.Active)
            .OrderByDescending(x => x.Role == MembershipRoles.SchoolAdmin)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (membership is null && !user.IsSuperAdmin)
        {
            return Result<TokenResponse>.Failure(
                Error.Forbidden("NO_ACTIVE_MEMBERSHIP", "No active school staff membership assigned to this account."));
        }

        // If SuperAdmin without school membership, assign platform scope tenant placeholder
        membership ??= new Membership
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = Guid.Empty,
            Role = MembershipRoles.SuperAdmin,
            Status = MembershipStatus.Active
        };

        var opaqueRefreshToken = _tokenService.GenerateOpaqueRefreshToken();
        var refreshTokenHash = _tokenService.HashRefreshToken(opaqueRefreshToken);
        var isMobile = string.Equals(command.Platform, "Android", StringComparison.OrdinalIgnoreCase);
        var refreshDays = isMobile ? 90 : 30;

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

        var tokens = _tokenService.GenerateTokens(user, membership, deviceSession);
        var finalResponse = new TokenResponse(
            AccessToken: tokens.AccessToken,
            RefreshToken: opaqueRefreshToken,
            ExpiresInSeconds: tokens.ExpiresInSeconds);

        _logger.LogInformation("Staff user {Email} logged in successfully on {Platform}", normalizedEmail, command.Platform);

        return Result<TokenResponse>.Success(finalResponse);
    }
}
