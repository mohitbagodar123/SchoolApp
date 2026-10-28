using Microsoft.EntityFrameworkCore;
using School.Identity.Application.Common;
using School.Identity.Contracts;
using School.Identity.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Identity.Application.Commands;

public record RevokeDeviceCommand(Guid SessionId) : ICommand<bool>;

public class RevokeDeviceCommandHandler : ICommandHandler<RevokeDeviceCommand, bool>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public RevokeDeviceCommandHandler(IIdentityDbContext dbContext, ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<bool>> HandleAsync(RevokeDeviceCommand command, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<bool>.Failure(Error.Unauthorized("UNAUTHENTICATED", "User is not authenticated."));
        }

        var session = await _dbContext.DeviceSessions
            .FirstOrDefaultAsync(x => x.Id == command.SessionId && x.UserId == _currentUser.UserId.Value, cancellationToken)
            .ConfigureAwait(false);

        if (session is null)
        {
            return Result<bool>.Failure(Error.NotFound("SESSION_NOT_FOUND", "Device session not found."));
        }

        session.Revoke();
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<bool>.Success(true);
    }
}

public record GetDevicesQuery : IQuery<List<DeviceSessionDto>>;

public class GetDevicesQueryHandler : IQueryHandler<GetDevicesQuery, List<DeviceSessionDto>>
{
    private readonly IIdentityDbContext _dbContext;
    private readonly ICurrentUser _currentUser;

    public GetDevicesQueryHandler(IIdentityDbContext dbContext, ICurrentUser currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<Result<List<DeviceSessionDto>>> HandleAsync(GetDevicesQuery query, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<List<DeviceSessionDto>>.Failure(Error.Unauthorized("UNAUTHENTICATED", "User is not authenticated."));
        }

        var userId = _currentUser.UserId.Value;
        var currentDeviceId = _currentUser.DeviceId;

        var devices = await _dbContext.DeviceSessions
            .Where(x => x.UserId == userId && !x.IsRevoked)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new DeviceSessionDto(
                x.Id,
                x.DeviceName,
                x.Platform,
                x.CreatedAt,
                x.ExpiresAt,
                currentDeviceId.HasValue && x.Id == currentDeviceId.Value))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Result<List<DeviceSessionDto>>.Success(devices);
    }
}
