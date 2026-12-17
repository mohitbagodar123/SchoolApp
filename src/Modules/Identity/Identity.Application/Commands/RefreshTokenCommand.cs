using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Application.Common;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Identity.Application.Commands;

public record RefreshTokenCommand(string RefreshToken) : ICommand<TokenResponse>;

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class RefreshTokenCommandHandler : ICommandHandler<RefreshTokenCommand, TokenResponse>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly ILogger<RefreshTokenCommandHandler> _logger;
    private readonly ITenantService? _tenantService;
    private static readonly TimeSpan GracePeriod = TimeSpan.FromSeconds(10);

    public RefreshTokenCommandHandler(
        IIdentityDbContext dbContext,
        ITokenService tokenService,
        ILogger<RefreshTokenCommandHandler> logger,
        ITenantService? tenantService = null)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _logger = logger;
        _tenantService = tenantService;
    }

    public async Task<Result<TokenResponse>> HandleAsync(RefreshTokenCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tokenHash = _tokenService.HashRefreshToken(command.RefreshToken);
        var now = DateTimeOffset.UtcNow;

        // 1. Look up active device session matching the presented refresh token hash
        var session = await _dbContext.DeviceSessions
            .FirstOrDefaultAsync(x => x.RefreshTokenHash == tokenHash, cancellationToken)
            .ConfigureAwait(false);

        // 2. Reuse Detection (AUTH-006)
        if (session is null)
        {
            // Check if this token was previously rotated
            var rotatedSession = await _dbContext.DeviceSessions
                .FirstOrDefaultAsync(x => x.PreviousRefreshTokenHash == tokenHash, cancellationToken)
                .ConfigureAwait(false);

            if (rotatedSession is not null)
            {
                // Check if within 10-second grace window for network retries
                if (rotatedSession.IsEligibleForGraceRetry(tokenHash, now, GracePeriod))
                {
                    _logger.LogWarning("Grace period retry detected for session {SessionId}", rotatedSession.Id);
                    var userG = await _dbContext.Users.FindAsync([rotatedSession.UserId], cancellationToken).ConfigureAwait(false);
                    if (userG is not null && !userG.IsLockedOut(now))
                    {
                        var membershipG = await _dbContext.Memberships
                            .FirstOrDefaultAsync(x => x.UserId == rotatedSession.UserId && x.TenantId == rotatedSession.TenantId && x.Status == MembershipStatus.Active, cancellationToken)
                            .ConfigureAwait(false);

                        if (membershipG is null && userG.IsSuperAdmin)
                        {
                            membershipG = new Membership
                            {
                                Id = Guid.CreateVersion7(),
                                UserId = userG.Id,
                                TenantId = rotatedSession.TenantId,
                                Role = MembershipRoles.SuperAdmin,
                                Status = MembershipStatus.Active
                            };
                        }

                        if (membershipG is not null)
                        {
                            var graceOpaqueToken = _tokenService.GenerateOpaqueRefreshToken();
                            var graceHash = _tokenService.HashRefreshToken(graceOpaqueToken);
                            var isMobileG = string.Equals(rotatedSession.Platform, "Android", StringComparison.OrdinalIgnoreCase);
                            rotatedSession.Rotate(graceHash, now.AddDays(isMobileG ? 90 : 30), now);
                            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                            var tokensG = _tokenService.GenerateTokens(userG, membershipG, rotatedSession);
                            return Result<TokenResponse>.Success(new TokenResponse(
                                AccessToken: tokensG.AccessToken,
                                RefreshToken: graceOpaqueToken,
                                ExpiresInSeconds: tokensG.ExpiresInSeconds));
                        }
                    }
                }

                // Outside grace period: TOKEN REUSE DETECTED! Revoke entire family!
                _logger.LogCritical("TOKEN REUSE DETECTED! FamilyId: {FamilyId}. Revoking all sessions in family.", rotatedSession.FamilyId);

                var compromisedSessions = await _dbContext.DeviceSessions
                    .Where(x => x.FamilyId == rotatedSession.FamilyId && !x.IsRevoked)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                foreach (var cs in compromisedSessions)
                {
                    cs.Revoke();
                }

                await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                return Result<TokenResponse>.Failure(
                    Error.Unauthorized("TOKEN_REUSED", "Suspicious token reuse detected. All sessions have been revoked for your security."));
            }

            return Result<TokenResponse>.Failure(Error.Unauthorized("INVALID_TOKEN", "Invalid refresh token."));
        }

        if (session.IsRevoked)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("SESSION_REVOKED", "This device session has been revoked."));
        }

        if (session.IsExpired(now))
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("TOKEN_EXPIRED", "The refresh token has expired. Please log in again."));
        }

        // Fetch User & Membership
        var user = await _dbContext.Users.FindAsync([session.UserId], cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("USER_NOT_FOUND", "User not found."));
        }

        if (user.IsLockedOut(now))
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("ACCOUNT_LOCKED", "Account is temporarily locked."));
        }

        var membership = await _dbContext.Memberships
            .FirstOrDefaultAsync(x => x.UserId == user.Id && x.TenantId == session.TenantId && x.Status == MembershipStatus.Active, cancellationToken)
            .ConfigureAwait(false);

        if (membership is null && !user.IsSuperAdmin)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("NO_ACTIVE_MEMBERSHIP", "User has no active membership in this school."));
        }

        if (!user.IsSuperAdmin &&
            session.TenantId != Guid.Empty &&
            _tenantService is not null &&
            !await _tenantService.IsTenantActiveAsync(session.TenantId, cancellationToken).ConfigureAwait(false))
        {
            return Result<TokenResponse>.Failure(
                Error.Forbidden("TENANT_SUSPENDED", "This school account has been suspended. Please contact platform support."));
        }

        membership ??= new Membership
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = session.TenantId,
            Role = MembershipRoles.SuperAdmin,
            Status = MembershipStatus.Active
        };

        // 3. Rotate refresh token (AUTH-006)
        var newOpaqueToken = _tokenService.GenerateOpaqueRefreshToken();
        var newHash = _tokenService.HashRefreshToken(newOpaqueToken);
        var isMobile = string.Equals(session.Platform, "Android", StringComparison.OrdinalIgnoreCase);
        var newExpiresAt = now.AddDays(isMobile ? 90 : 30);

        session.Rotate(newHash, newExpiresAt, now);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        // 4. Issue new tokens
        var tokens = _tokenService.GenerateTokens(user, membership, session);
        var finalResponse = new TokenResponse(
            AccessToken: tokens.AccessToken,
            RefreshToken: newOpaqueToken,
            ExpiresInSeconds: tokens.ExpiresInSeconds);

        return Result<TokenResponse>.Success(finalResponse);
    }
}
