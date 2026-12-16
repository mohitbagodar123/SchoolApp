using Microsoft.EntityFrameworkCore;
using School.Audit.Application.Common;
using School.Audit.Contracts;
using School.SharedKernel.MultiTenancy;

namespace School.Audit.Infrastructure.Services;

public sealed class PlatformAuditReader : IPlatformAuditReader
{
    private static readonly string[] LoginActions =
    [
        "STAFF_LOGIN_SUCCESS",
        "PARENT_LOGIN_SUCCESS",
        "SUPERADMIN_LOGIN_SUCCESS",
        "LOGIN_FAILED",
        "LOGIN_BLOCKED_SUSPENDED"
    ];

    private readonly IAuditDbContext _db;
    private readonly ISystemScope _systemScope;

    public PlatformAuditReader(IAuditDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<List<PlatformAuditLoginEntryDto>> GetRecentLoginEventsAsync(
        Guid? tenantId = null,
        string? role = null,
        string? action = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Query platform-wide login audit events");

        var query = _db.AuditLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(a => LoginActions.Contains(a.Action));

        if (tenantId.HasValue && tenantId.Value != Guid.Empty)
        {
            query = query.Where(a => a.TenantId == tenantId.Value);
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var normalizedRole = role.Trim();
            query = query.Where(a => a.ActorRole == normalizedRole);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var normalizedAction = action.Trim().ToUpperInvariant();
            query = query.Where(a => a.Action == normalizedAction);
        }

        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 200);

        return await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .Select(a => new PlatformAuditLoginEntryDto(
                a.Id,
                a.TenantId,
                a.ActorUserId,
                a.ActorRole,
                a.Action,
                a.AfterStateJson,
                a.IpAddress,
                a.Timestamp))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<int> GetLoginCountSinceAsync(
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Count platform-wide successful logins since timestamp");

        return await _db.AuditLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(a => a.Timestamp >= sinceUtc &&
                        (a.Action == "STAFF_LOGIN_SUCCESS" ||
                         a.Action == "PARENT_LOGIN_SUCCESS" ||
                         a.Action == "SUPERADMIN_LOGIN_SUCCESS"))
            .CountAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
