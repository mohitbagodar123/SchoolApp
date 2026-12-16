using FluentValidation;
using Microsoft.EntityFrameworkCore;
using School.Identity.Application.Common;
using School.Identity.Contracts;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Identity.Application.Commands;

public record SwitchSchoolCommand(Guid TargetTenantId) : ICommand<TokenResponse>;

public class SwitchSchoolCommandValidator : AbstractValidator<SwitchSchoolCommand>
{
    public SwitchSchoolCommandValidator()
    {
        RuleFor(x => x.TargetTenantId).NotEmpty();
    }
}

public class SwitchSchoolCommandHandler : ICommandHandler<SwitchSchoolCommand, TokenResponse>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly ITokenService _tokenService;
    private readonly ITenantService? _tenantService;

    public SwitchSchoolCommandHandler(
        IIdentityDbContext dbContext,
        ICurrentUser currentUser,
        ITokenService tokenService,
        ITenantService? tenantService = null)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tokenService = tokenService;
        _tenantService = tenantService;
    }

    public async Task<Result<TokenResponse>> HandleAsync(SwitchSchoolCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("UNAUTHENTICATED", "User is not authenticated."));
        }

        var userId = _currentUser.UserId.Value;

        // Verify that user holds an active membership in the target school (AUTH-007)
        var targetMembership = await _dbContext.Memberships
            .FirstOrDefaultAsync(x => x.UserId == userId && x.TenantId == command.TargetTenantId && x.Status == MembershipStatus.Active, cancellationToken)
            .ConfigureAwait(false);

        if (targetMembership is null)
        {
            return Result<TokenResponse>.Failure(
                Error.Forbidden("MEMBERSHIP_NOT_FOUND", "You do not hold an active membership in the selected school."));
        }

        if (_tenantService is not null &&
            !await _tenantService.IsTenantActiveAsync(command.TargetTenantId, cancellationToken).ConfigureAwait(false))
        {
            return Result<TokenResponse>.Failure(
                Error.Forbidden("TENANT_SUSPENDED", "This school account has been suspended. Please contact platform support."));
        }

        var user = await _dbContext.Users.FindAsync([userId], cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("USER_NOT_FOUND", "User not found."));
        }

        var now = DateTimeOffset.UtcNow;
        if (user.IsLockedOut(now))
        {
            return Result<TokenResponse>.Failure(Error.Unauthorized("ACCOUNT_LOCKED", "Account is temporarily locked."));
        }

        // Revoke current device session and link family on school switch
        var familyId = Guid.CreateVersion7();
        if (_currentUser.DeviceId is { } currentDeviceId)
        {
            var currentSession = await _dbContext.DeviceSessions
                .FirstOrDefaultAsync(x => x.Id == currentDeviceId && x.UserId == userId, cancellationToken)
                .ConfigureAwait(false);
            if (currentSession is not null)
            {
                familyId = currentSession.FamilyId;
                currentSession.Revoke();
            }
        }

        // Create device session scoped to the new tenant
        var opaqueRefreshToken = _tokenService.GenerateOpaqueRefreshToken();
        var hash = _tokenService.HashRefreshToken(opaqueRefreshToken);

        var deviceSession = new DeviceSession
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TenantId = targetMembership.TenantId,
            DeviceName = "School Switch",
            Platform = "App",
            RefreshTokenHash = hash,
            FamilyId = familyId,
            ExpiresAt = now.AddDays(30),
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.DeviceSessions.Add(deviceSession);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var tokens = _tokenService.GenerateTokens(user, targetMembership, deviceSession);
        var finalResponse = new TokenResponse(
            AccessToken: tokens.AccessToken,
            RefreshToken: opaqueRefreshToken,
            ExpiresInSeconds: tokens.ExpiresInSeconds);

        return Result<TokenResponse>.Success(finalResponse);
    }
}
