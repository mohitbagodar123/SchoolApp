using Microsoft.EntityFrameworkCore;
using School.Fees.Contracts;
using School.Fees.Domain.Enums;
using School.Fees.Infrastructure.Persistence;

namespace School.Fees.Infrastructure.Services;

public sealed class FeeCollectionAnalyticsService : IFeeCollectionAnalyticsService
{
    private readonly FeesDbContext _db;

    public FeeCollectionAnalyticsService(FeesDbContext db)
    {
        _db = db;
    }

    public async Task<List<MonthlyFeeCollectionDto>> GetMonthlyCollectionsAsync(
        Guid tenantId,
        DateOnly fromMonth,
        DateOnly toMonth,
        CancellationToken cancellationToken = default)
    {
        var startUtc = new DateTimeOffset(fromMonth.Year, fromMonth.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var endMonthStart = new DateTimeOffset(toMonth.Year, toMonth.Month, 1, 0, 0, 0, TimeSpan.Zero).AddMonths(1);

        var payments = await _db.FeePayments
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.Status == PaymentStatus.Succeeded)
            .Select(p => new { Date = p.PaidAt ?? p.CreatedAt, p.Amount })
            .Where(p => p.Date >= startUtc && p.Date < endMonthStart)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return payments
            .GroupBy(p => new { p.Date.Year, p.Date.Month })
            .Select(g => new MonthlyFeeCollectionDto(g.Key.Year, g.Key.Month, g.Sum(x => x.Amount)))
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToList();
    }
}
