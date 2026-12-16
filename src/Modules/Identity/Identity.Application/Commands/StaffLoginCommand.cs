using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Audit.Contracts;
using School.Identity.Application.Common;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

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
    private readonly ITenantService? _tenantService;
    private readonly IAuditWriter? _auditWriter;
    private readonly ISystemScope? _systemScope;

    public StaffLoginCommandHandler(
        IIdentityDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        ILogger<StaffLoginCommandHandler> logger,
        ITenantService? tenantService = null,
        IAuditWriter? auditWriter = null,
        ISystemScope? systemScope = null)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _logger = logger;
        _tenantService = tenantService;
        _auditWriter = auditWriter;
        _systemScope = systemScope;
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
            var maxAttempts = user.IsSuperAdmin ? 3 : 5;
            var lockoutMinutes = user.IsSuperAdmin ? 30 : 15;
            user.RecordFailedLogin(now, maxAttempts, lockoutMinutes);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            if (user.IsLockedOut(now))
            {
                return Result<TokenResponse>.Failure(
                    Error.Conflict("ACCOUNT_LOCKED", $"Account locked due to {maxAttempts} consecutive failed login attempts."));
            }

            var failedMembership = await _dbContext.Memberships
                .AsNoTracking()
                .Where(x => x.UserId == user.Id && x.Status == MembershipStatus.Active)
                .OrderByDescending(x => x.Role == MembershipRoles.SchoolAdmin)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            await LoginAuditHelper.TryWriteLoginEventAsync(
                _auditWriter,
                _systemScope,
                failedMembership?.TenantId ?? Guid.Empty,
                user.Id,
                user.IsSuperAdmin ? MembershipRoles.SuperAdmin : (failedMembership?.Role ?? "Staff"),
                "LOGIN_FAILED",
                "User",
                user.Id.ToString(),
                command.Platform,
                command.DeviceName,
                "Invalid password",
                cancellationToken).ConfigureAwait(false);

            return Result<TokenResponse>.Failure(
                Error.Unauthorized("INVALID_CREDENTIALS", "Invalid email or password."));
        }

        // Successful password verification
        user.ResetFailedLogins();

        // SuperAdmin requires secondary Platform Master PIN verification before issuing tokens
        if (user.IsSuperAdmin)
        {
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            var challengeToken = _tokenService.GenerateMfaChallengeToken(user.Id, command.DeviceName, command.Platform);
            _logger.LogInformation("SuperAdmin user {UserId} passed primary authentication; MFA challenge issued", user.Id);

            return Result<TokenResponse>.Success(new TokenResponse(
                AccessToken: string.Empty,
                RefreshToken: string.Empty,
                ExpiresInSeconds: 0,
                MfaRequired: true,
                MfaChallengeToken: challengeToken));
        }

        // Resolve staff membership (SchoolAdmin, Teacher, Principal, etc.)
        var membership = await _dbContext.Memberships
            .Where(x => x.UserId == user.Id && x.Status == MembershipStatus.Active)
            .OrderByDescending(x => x.Role == MembershipRoles.SchoolAdmin)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (membership is null)
        {
            return Result<TokenResponse>.Failure(
                Error.Forbidden("NO_ACTIVE_MEMBERSHIP", "No active school staff membership assigned to this account."));
        }

        if (_tenantService is not null &&
            !await _tenantService.IsTenantActiveAsync(membership.TenantId, cancellationToken).ConfigureAwait(false))
        {
            await LoginAuditHelper.TryWriteLoginEventAsync(
                _auditWriter,
                _systemScope,
                membership.TenantId,
                user.Id,
                membership.Role,
                "LOGIN_BLOCKED_SUSPENDED",
                "User",
                user.Id.ToString(),
                command.Platform,
                command.DeviceName,
                "School suspended",
                cancellationToken).ConfigureAwait(false);

            return Result<TokenResponse>.Failure(
                Error.Forbidden("TENANT_SUSPENDED", "This school account has been suspended. Please contact platform support."));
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

        await LoginAuditHelper.TryWriteLoginEventAsync(
            _auditWriter,
            _systemScope,
            membership.TenantId,
            user.Id,
            membership.Role,
            "STAFF_LOGIN_SUCCESS",
            "DeviceSession",
            deviceSession.Id.ToString(),
            command.Platform,
            command.DeviceName,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var tokens = _tokenService.GenerateTokens(user, membership, deviceSession);
        var finalResponse = new TokenResponse(
            AccessToken: tokens.AccessToken,
            RefreshToken: opaqueRefreshToken,
            ExpiresInSeconds: tokens.ExpiresInSeconds,
            MustChangePassword: user.MustChangePassword);

        _logger.LogInformation("Staff user {UserId} logged in successfully on {Platform}", user.Id, command.Platform);

        return Result<TokenResponse>.Success(finalResponse);
    }
}
