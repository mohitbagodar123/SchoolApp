using Microsoft.EntityFrameworkCore;
using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Contracts.DTOs;
using School.Messaging.Domain.Enums;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Messaging.Application.Queries;

public record GetInboxQuery(int Page = 1, int PageSize = 50) : IQuery<List<InboxItemDto>>;

public class GetInboxQueryHandler : IQueryHandler<GetInboxQuery, List<InboxItemDto>>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public GetInboxQueryHandler(IMessagingDbContext db, ITenantContext tenantContext, ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<List<InboxItemDto>>> HandleAsync(GetInboxQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<InboxItemDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var userId = _currentUser.UserId;
        if (!userId.HasValue || userId.Value == Guid.Empty)
        {
            return Result<List<InboxItemDto>>.Success([]);
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var ninetyDaysAgo = DateTimeOffset.UtcNow.AddDays(-90);

        var items = await _db.Deliveries
            .AsNoTracking()
            .Include(d => d.Notification)
            .Where(d => d.TenantId == tenantId.Value &&
                        d.RecipientId == userId.Value &&
                        d.CreatedAt >= ninetyDaysAgo)
            .OrderByDescending(d => d.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new InboxItemDto(
                d.Id,
                d.NotificationId,
                d.Notification.Title,
                d.Notification.Body,
                d.Notification.Type.ToString(),
                d.Notification.Priority.ToString(),
                d.Channel.ToString(),
                d.Notification.RequiresAction,
                d.ActionResponse,
                d.ReadAt != null,
                d.SentAt ?? d.CreatedAt,
                d.Notification.TargetRoute,
                d.Notification.Metadata,
                d.Notification.Attachments))
            .ToListAsync(cancellationToken);

        return Result<List<InboxItemDto>>.Success(items);
    }
}

public record GetNotificationStatsQuery(Guid NotificationId) : IQuery<NotificationStatsDto>;

public class GetNotificationStatsQueryHandler : IQueryHandler<GetNotificationStatsQuery, NotificationStatsDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetNotificationStatsQueryHandler(IMessagingDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<NotificationStatsDto>> HandleAsync(GetNotificationStatsQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<NotificationStatsDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var deliveries = await _db.Deliveries
            .AsNoTracking()
            .Where(d => d.TenantId == tenantId.Value && d.NotificationId == query.NotificationId)
            .ToListAsync(cancellationToken);

        var total = deliveries.Count;
        var queued = deliveries.Count(d => d.Status == DeliveryStatus.Queued);
        var dispatched = deliveries.Count(d => d.Status == DeliveryStatus.Dispatched);
        var delivered = deliveries.Count(d => d.Status == DeliveryStatus.Delivered || d.Status == DeliveryStatus.Read);
        var read = deliveries.Count(d => d.Status == DeliveryStatus.Read);
        var failed = deliveries.Count(d => d.Status == DeliveryStatus.Failed);
        var dead = deliveries.Count(d => d.Status == DeliveryStatus.Dead);

        var dto = new NotificationStatsDto(query.NotificationId, total, queued, dispatched, delivered, read, failed, dead);
        return Result<NotificationStatsDto>.Success(dto);
    }
}

public record GetSmsUsageQuery(string? YearMonth = null) : IQuery<SmsUsageDto>;

public class GetSmsUsageQueryHandler : IQueryHandler<GetSmsUsageQuery, SmsUsageDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetSmsUsageQueryHandler(IMessagingDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<SmsUsageDto>> HandleAsync(GetSmsUsageQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SmsUsageDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var ym = !string.IsNullOrWhiteSpace(query.YearMonth)
            ? query.YearMonth.Trim()
            : DateTimeOffset.UtcNow.ToString("yyyy-MM");

        var ledger = await _db.SmsLedgers
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.TenantId == tenantId.Value && l.YearMonth == ym, cancellationToken);

        if (ledger == null)
        {
            return Result<SmsUsageDto>.Success(new SmsUsageDto(tenantId.Value, ym, 5000, 0, 5000, 500, 0.0, false));
        }

        var dto = new SmsUsageDto(
            ledger.TenantId,
            ledger.YearMonth,
            ledger.CreditsCap,
            ledger.CreditsUsed,
            ledger.CreditsRemaining,
            ledger.ReservedAllowance,
            ledger.UsagePercentage,
            ledger.IsAtOrAbove80Percent);

        return Result<SmsUsageDto>.Success(dto);
    }
}

public record GetUnreadCountQuery : IQuery<UnreadCountDto>;

public class GetUnreadCountQueryHandler : IQueryHandler<GetUnreadCountQuery, UnreadCountDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public GetUnreadCountQueryHandler(IMessagingDbContext db, ITenantContext tenantContext, ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<UnreadCountDto>> HandleAsync(GetUnreadCountQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        var userId = _currentUser.UserId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty || !userId.HasValue || userId.Value == Guid.Empty)
        {
            return Result<UnreadCountDto>.Success(new UnreadCountDto(0));
        }

        var ninetyDaysAgo = DateTimeOffset.UtcNow.AddDays(-90);
        var count = await _db.Deliveries
            .AsNoTracking()
            .CountAsync(d => d.TenantId == tenantId.Value &&
                             d.RecipientId == userId.Value &&
                             d.ReadAt == null &&
                             d.CreatedAt >= ninetyDaysAgo, cancellationToken);

        return Result<UnreadCountDto>.Success(new UnreadCountDto(count));
    }
}
