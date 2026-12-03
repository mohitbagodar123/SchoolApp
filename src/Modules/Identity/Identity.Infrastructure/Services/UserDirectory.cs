using Microsoft.EntityFrameworkCore;
using School.Identity.Application.Common;
using School.Identity.Contracts;
using School.Identity.Domain.Entities;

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

    public async Task<IReadOnlyList<Guid>> GetUserIdsByRoleAsync(Guid tenantId, string role, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return [];
        }

        var normalizedRole = role.Trim();
        return await _dbContext.Memberships
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId &&
                        m.Status == MembershipStatus.Active &&
                        m.Role == normalizedRole)
            .Select(m => m.UserId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveUserIdsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Memberships
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.Status == MembershipStatus.Active)
            .Select(m => m.UserId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Guid?> GetUserIdByMobileAsync(Guid tenantId, string mobile, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(mobile))
        {
            return null;
        }

        var trimmed = mobile.Trim();
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        var last10 = digits.Length > 10 ? digits[^10..] : digits;

        return await (
            from m in _dbContext.Memberships.AsNoTracking()
            join u in _dbContext.Users.AsNoTracking() on m.UserId equals u.Id
            where m.TenantId == tenantId
                  && m.Status == MembershipStatus.Active
                  && (u.Mobile == trimmed || u.Mobile == digits || u.Mobile == last10)
            select (Guid?)u.Id
        ).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
    }
}
