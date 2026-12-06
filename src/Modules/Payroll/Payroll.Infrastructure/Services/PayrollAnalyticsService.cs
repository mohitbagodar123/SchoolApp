using Microsoft.EntityFrameworkCore;
using School.Payroll.Contracts;
using School.Payroll.Domain.Entities;
using School.Payroll.Infrastructure.Persistence;

namespace School.Payroll.Infrastructure.Services;

public sealed class PayrollAnalyticsService : IPayrollAnalyticsService
{
    private readonly PayrollDbContext _db;

    public PayrollAnalyticsService(PayrollDbContext db)
    {
        _db = db;
    }

    public async Task<List<MonthlyPayrollTotalDto>> GetMonthlyTotalsAsync(
        Guid tenantId,
        DateOnly fromMonth,
        DateOnly toMonth,
        CancellationToken cancellationToken = default)
    {
        var fromKey = fromMonth.Year * 100 + fromMonth.Month;
        var toKey = toMonth.Year * 100 + toMonth.Month;

        var runs = await _db.PayrollRuns
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId &&
                        r.Status == PayrollRunStatus.Finalized &&
                        (r.Year * 100 + r.Month) >= fromKey &&
                        (r.Year * 100 + r.Month) <= toKey)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return runs
            .GroupBy(r => new { r.Year, r.Month })
            .Select(g => new MonthlyPayrollTotalDto(
                g.Key.Year,
                g.Key.Month,
                g.Sum(x => x.TotalNetPay),
                g.Sum(x => x.TotalGrossPay)))
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToList();
    }
}
