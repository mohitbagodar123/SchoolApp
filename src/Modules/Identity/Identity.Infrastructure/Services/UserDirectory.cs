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

    public async Task<Dictionary<Guid, PlatformTenantUserStatsDto>> GetPlatformTenantUserStatsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff30d = DateTimeOffset.UtcNow.AddDays(-30);

        var membershipStats = await _dbContext.Memberships
            .AsNoTracking()
            .Where(m => m.Status == MembershipStatus.Active && m.TenantId != Guid.Empty)
            .GroupBy(m => m.TenantId)
            .Select(g => new
            {
                TenantId = g.Key,
                ActiveUserCount = g.Select(m => m.UserId).Distinct().Count(),
                StaffCount = g.Where(m => m.Role != MembershipRoles.Parent && m.Role != MembershipRoles.Student)
                    .Select(m => m.UserId)
                    .Distinct()
                    .Count(),
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var sessionStats = await _dbContext.DeviceSessions
            .AsNoTracking()
            .Where(s => s.TenantId != Guid.Empty)
            .GroupBy(s => s.TenantId)
            .Select(g => new
            {
                TenantId = g.Key,
                ActiveUsers30d = g.Where(s => !s.IsRevoked && s.CreatedAt >= cutoff30d)
                    .Select(s => s.UserId)
                    .Distinct()
                    .Count(),
                LastLoginAt = (DateTimeOffset?)g.Max(s => s.CreatedAt),
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var sessionMap = sessionStats.ToDictionary(s => s.TenantId);
        var result = new Dictionary<Guid, PlatformTenantUserStatsDto>();

        foreach (var m in membershipStats)
        {
            sessionMap.TryGetValue(m.TenantId, out var sess);
            result[m.TenantId] = new PlatformTenantUserStatsDto(
                m.TenantId,
                m.ActiveUserCount,
                m.StaffCount,
                sess?.ActiveUsers30d ?? 0,
                sess?.LastLoginAt);
        }

        foreach (var s in sessionStats)
        {
            if (!result.ContainsKey(s.TenantId))
            {
                result[s.TenantId] = new PlatformTenantUserStatsDto(
                    s.TenantId,
                    0,
                    0,
                    s.ActiveUsers30d,
                    s.LastLoginAt);
            }
        }

        return result;
    }

    public async Task<Dictionary<Guid, UserDisplayLabelDto>> GetUserDisplayLabelsAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, UserDisplayLabelDto>();
        }

        var users = await _dbContext.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.Email, u.Mobile })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return users.ToDictionary(
            u => u.Id,
            u =>
            {
                var label = !string.IsNullOrWhiteSpace(u.Email)
                    ? u.Email!
                    : MaskMobile(u.Mobile);
                return new UserDisplayLabelDto(u.Id, label);
            });
    }

    private static string MaskMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return "Unknown";
        var trimmed = mobile.Trim();
        return trimmed.Length <= 4 ? trimmed : $"****{trimmed[^4..]}";
    }
}
