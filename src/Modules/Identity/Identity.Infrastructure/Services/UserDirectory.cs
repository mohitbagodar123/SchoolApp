using Microsoft.EntityFrameworkCore;
using School.Identity.Application.Common;
using School.Identity.Contracts;

namespace School.Identity.Infrastructure.Services;

public sealed class UserDirectory : IUserDirectory
{
    private readonly IIdentityDbContext _dbContext;

    public UserDirectory(IIdentityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string?> GetUserMobileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.Mobile)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
