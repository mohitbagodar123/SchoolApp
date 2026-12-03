using Microsoft.EntityFrameworkCore;
using School.Identity.Application.Common;
using School.Identity.Contracts;
using School.Identity.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Queries;

public record GetMeQuery : IQuery<UserProfileDto>;

public class GetMeQueryHandler : IQueryHandler<GetMeQuery, UserProfileDto>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public GetMeQueryHandler(IIdentityDbContext dbContext, ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<UserProfileDto>> HandleAsync(GetMeQuery query, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null || _currentUser.TenantId is null)
        {
            return Result<UserProfileDto>.Failure(Error.Unauthorized("UNAUTHENTICATED", "User is not authenticated."));
        }

        var userId = _currentUser.UserId.Value;
        var tenantId = _currentUser.TenantId.Value;

        var user = await _dbContext.Users.FindAsync([userId], cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Result<UserProfileDto>.Failure(Error.NotFound("USER_NOT_FOUND", "User profile not found."));
        }

        var membership = await _dbContext.Memberships
            .FirstOrDefaultAsync(x => x.UserId == userId && x.TenantId == tenantId, cancellationToken)
            .ConfigureAwait(false);

        var profile = new UserProfileDto(
            Id: user.Id,
            Mobile: user.Mobile,
            Email: user.Email,
            Role: membership?.Role ?? _currentUser.Role ?? "User",
            TenantId: tenantId,
            MembershipId: membership?.Id ?? Guid.Empty,
            IsSuperAdmin: user.IsSuperAdmin,
            MustChangePassword: user.MustChangePassword);

        return Result<UserProfileDto>.Success(profile);
    }
}

public record GetMembershipsQuery : IQuery<List<MembershipDto>>;

public class GetMembershipsQueryHandler : IQueryHandler<GetMembershipsQuery, List<MembershipDto>>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public GetMembershipsQueryHandler(IIdentityDbContext dbContext, ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<List<MembershipDto>>> HandleAsync(GetMembershipsQuery query, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<List<MembershipDto>>.Failure(Error.Unauthorized("UNAUTHENTICATED", "User is not authenticated."));
        }

        var userId = _currentUser.UserId.Value;

        var memberships = await _dbContext.Memberships
            .Where(x => x.UserId == userId && x.Status == "Active")
            .Select(x => new MembershipDto(
                x.Id,
                x.TenantId,
                x.Role,
                x.Status,
                x.StaffId,
                x.StudentId,
                x.GuardianId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Result<List<MembershipDto>>.Success(memberships);
    }
}
