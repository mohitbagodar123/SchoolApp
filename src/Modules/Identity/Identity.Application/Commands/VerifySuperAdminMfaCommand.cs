using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.Identity.Application.Common;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Commands;

public record VerifySuperAdminMfaCommand(
    string MfaChallengeToken,
    string MasterPin,
    string? DeviceName = null,
    string? Platform = null) : ICommand<TokenResponse>;

public class VerifySuperAdminMfaCommandValidator : AbstractValidator<VerifySuperAdminMfaCommand>
{
    public VerifySuperAdminMfaCommandValidator()
    {
        RuleFor(x => x.MfaChallengeToken).NotEmpty();
        RuleFor(x => x.MasterPin).NotEmpty().MinimumLength(4);
    }
}

public class VerifySuperAdminMfaCommandHandler : ICommandHandler<VerifySuperAdminMfaCommand, TokenResponse>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IConfiguration _configuration;
    private readonly IAuditWriter _auditWriter;
    private readonly ISystemScope _systemScope;
    private readonly ILogger<VerifySuperAdminMfaCommandHandler> _logger;

    public VerifySuperAdminMfaCommandHandler(
        IIdentityDbContext dbContext,
        ITokenService tokenService,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        IAuditWriter auditWriter,
        ISystemScope systemScope,
        ILogger<VerifySuperAdminMfaCommandHandler> logger)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _auditWriter = auditWriter;
        _systemScope = systemScope;
        _logger = logger;
    }

    public async Task<Result<TokenResponse>> HandleAsync(VerifySuperAdminMfaCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var payload = _tokenService.ValidateMfaChallengeToken(command.MfaChallengeToken);
        if (payload is null)
        {
            return Result<TokenResponse>.Failure(
                Error.Unauthorized("INVALID_MFA_CHALLENGE", "MFA challenge is invalid or expired. Please sign in again."));
        }

        var now = DateTimeOffset.UtcNow;
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Id == payload.UserId, cancellationToken)
            .ConfigureAwait(false);

        if (user is null || !user.IsSuperAdmin)
        {
            return Result<TokenResponse>.Failure(
                Error.Unauthorized("INVALID_MFA_CHALLENGE", "MFA challenge is invalid."));
        }

        if (user.IsLockedOut(now))
        {
            var remainingMinutes = (int)Math.Ceiling((user.LockoutEnd!.Value - now).TotalMinutes);
            return Result<TokenResponse>.Failure(
                Error.Conflict("ACCOUNT_LOCKED", $"SuperAdmin account is locked. Try again in {remainingMinutes} minutes."));
        }

        if (!VerifyMasterPin(command.MasterPin))
        {
            user.RecordFailedLogin(now, maxAttempts: 3, lockoutMinutes: 30);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            using (_systemScope.Begin("SuperAdmin MFA failure audit"))
            {
                await _auditWriter.WriteAsync(new CreateAuditEntryDto(
                    Guid.Empty,
                    user.Id,
                    MembershipRoles.SuperAdmin,
                    "SUPERADMIN_MFA_FAILED",
                    "User",
                    user.Id.ToString()),
                    cancellationToken).ConfigureAwait(false);
            }

            if (user.IsLockedOut(now))
            {
                return Result<TokenResponse>.Failure(
                    Error.Conflict("ACCOUNT_LOCKED", "SuperAdmin account locked due to 3 consecutive failed Master PIN attempts."));
            }

            return Result<TokenResponse>.Failure(
                Error.Unauthorized("INVALID_MASTER_PIN", "Invalid Platform Master PIN."));
        }

        user.ResetFailedLogins();

        var membership = new Membership
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = Guid.Empty,
            Role = MembershipRoles.SuperAdmin,
            Status = MembershipStatus.Active
        };

        var opaqueRefreshToken = _tokenService.GenerateOpaqueRefreshToken();
        var refreshTokenHash = _tokenService.HashRefreshToken(opaqueRefreshToken);
        var deviceName = string.IsNullOrWhiteSpace(command.DeviceName) ? payload.DeviceName : command.DeviceName.Trim();
        var platform = string.IsNullOrWhiteSpace(command.Platform) ? payload.Platform : command.Platform.Trim();

        // Restrict SuperAdmin refresh token lifetime to 4 hours
        var deviceSession = new DeviceSession
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = Guid.Empty,
            DeviceName = deviceName,
            Platform = platform,
            RefreshTokenHash = refreshTokenHash,
            FamilyId = Guid.CreateVersion7(),
            ExpiresAt = now.AddHours(4),
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.DeviceSessions.Add(deviceSession);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        using (_systemScope.Begin("SuperAdmin MFA success audit"))
        {
            await _auditWriter.WriteAsync(new CreateAuditEntryDto(
                Guid.Empty,
                user.Id,
                MembershipRoles.SuperAdmin,
                "SUPERADMIN_LOGIN_SUCCESS",
                "DeviceSession",
                deviceSession.Id.ToString()),
                cancellationToken).ConfigureAwait(false);
        }

        var tokens = _tokenService.GenerateTokens(user, membership, deviceSession);
        _logger.LogInformation("SuperAdmin user {UserId} completed MFA on {Platform}", user.Id, platform);

        return Result<TokenResponse>.Success(new TokenResponse(
            AccessToken: tokens.AccessToken,
            RefreshToken: opaqueRefreshToken,
            ExpiresInSeconds: tokens.ExpiresInSeconds));
    }

    private bool VerifyMasterPin(string providedPin)
    {
        var configuredHash = _configuration["SuperAdmin:MasterPinHash"];
        if (!string.IsNullOrWhiteSpace(configuredHash))
        {
            return _passwordHasher.VerifyPassword(providedPin, configuredHash);
        }

        var configuredPin = _configuration["SuperAdmin:MasterPin"];
        if (string.IsNullOrWhiteSpace(configuredPin))
        {
            return false;
        }

        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(configuredPin));
        var actualHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedPin));
        return CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
    }
}
