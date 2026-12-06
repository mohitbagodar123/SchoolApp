using System.Globalization;
using Microsoft.EntityFrameworkCore;
using School.Dashboard.Application.Commands;
using School.Dashboard.Application.Common;
using School.Dashboard.Contracts.DTOs;
using School.Fees.Contracts;
using School.Identity.Contracts;
using School.Payroll.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Dashboard.Application.Queries;

public record GetSchoolExpensesQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    string? Category = null,
    bool IncludeVoided = false) : IQuery<List<SchoolExpenseDto>>;

public class GetSchoolExpensesQueryHandler : IQueryHandler<GetSchoolExpensesQuery, List<SchoolExpenseDto>>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public GetSchoolExpensesQueryHandler(
        IDashboardDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<List<SchoolExpenseDto>>> HandleAsync(
        GetSchoolExpensesQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!PrincipalFinanceAccessHelper.IsPrincipalOrAdmin(_currentUser))
        {
            return Result<List<SchoolExpenseDto>>.Failure(
                Error.Forbidden("FINANCE_FORBIDDEN", "Only the Principal or School Admin can view school expenses."));
        }

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<SchoolExpenseDto>>.Failure(
                Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.SchoolExpenses
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId.Value);

        if (!query.IncludeVoided)
        {
            dbQuery = dbQuery.Where(x => !x.IsVoided);
        }

        if (query.FromDate.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.ExpenseDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.ExpenseDate <= query.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var cat = query.Category.Trim();
            dbQuery = dbQuery.Where(x => x.Category == cat);
        }

        var items = await dbQuery
            .OrderByDescending(x => x.ExpenseDate)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Result<List<SchoolExpenseDto>>.Success(items.Select(x => x.ToDto()).ToList());
    }
}

public record GetPrincipalFinancialGrowthQuery(string Period = "6m") : IQuery<PrincipalFinancialGrowthDto>;

public class GetPrincipalFinancialGrowthQueryHandler
    : IQueryHandler<GetPrincipalFinancialGrowthQuery, PrincipalFinancialGrowthDto>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IFeeCollectionAnalyticsService _feeAnalytics;
    private readonly IPayrollAnalyticsService _payrollAnalytics;

    public GetPrincipalFinancialGrowthQueryHandler(
        IDashboardDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IFeeCollectionAnalyticsService feeAnalytics,
        IPayrollAnalyticsService payrollAnalytics)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _feeAnalytics = feeAnalytics;
        _payrollAnalytics = payrollAnalytics;
    }

    public async Task<Result<PrincipalFinancialGrowthDto>> HandleAsync(
        GetPrincipalFinancialGrowthQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!PrincipalFinanceAccessHelper.IsPrincipalOrAdmin(_currentUser))
        {
            return Result<PrincipalFinancialGrowthDto>.Failure(
                Error.Forbidden("FINANCE_FORBIDDEN", "Only the Principal or School Admin can view financial growth."));
        }

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<PrincipalFinancialGrowthDto>.Failure(
                Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (normalizedPeriod, fromMonth, toMonth) = ResolvePeriodBounds(query.Period, today);
        var endDateExclusive = toMonth.AddMonths(1);

        var feeCollections = await _feeAnalytics
            .GetMonthlyCollectionsAsync(tenantId.Value, fromMonth, toMonth, cancellationToken)
            .ConfigureAwait(false);

        var payrollTotals = await _payrollAnalytics
            .GetMonthlyTotalsAsync(tenantId.Value, fromMonth, toMonth, cancellationToken)
            .ConfigureAwait(false);

        var expenses = await _db.SchoolExpenses
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId.Value &&
                        !x.IsVoided &&
                        x.ExpenseDate >= fromMonth &&
                        x.ExpenseDate < endDateExclusive)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var feeByMonth = feeCollections.ToDictionary(x => (x.Year, x.Month), x => x.TotalCollected);
        var salaryByMonth = payrollTotals.ToDictionary(x => (x.Year, x.Month), x => x.TotalNetPay);
        var expenseByMonth = expenses
            .GroupBy(x => (x.ExpenseDate.Year, x.ExpenseDate.Month))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        var series = new List<MonthlyCashflowPointDto>();
        var cursor = fromMonth;
        while (cursor <= toMonth)
        {
            var key = (cursor.Year, cursor.Month);
            feeByMonth.TryGetValue(key, out var fee);
            salaryByMonth.TryGetValue(key, out var salary);
            expenseByMonth.TryGetValue(key, out var otherExp);
            var profit = fee - salary - otherExp;
            var label = cursor.ToString("MMM yy", CultureInfo.InvariantCulture);

            series.Add(new MonthlyCashflowPointDto(cursor.Year, cursor.Month, label, fee, salary, otherExp, profit));
            cursor = cursor.AddMonths(1);
        }

        var totalFee = series.Sum(s => s.FeeCollected);
        var totalSalaries = series.Sum(s => s.SalariesPaid);
        var totalExpenses = series.Sum(s => s.OtherExpenses);
        var netProfit = totalFee - totalSalaries - totalExpenses;
        var marginPct = totalFee > 0 ? Math.Round((netProfit / totalFee) * 100m, 2) : 0m;

        var categoryBreakdown = expenses
            .GroupBy(x => x.Category)
            .Select(g => new ExpenseCategoryTotalDto(g.Key, g.Sum(x => x.Amount), g.Count()))
            .OrderByDescending(c => c.TotalAmount)
            .ToList();

        return Result<PrincipalFinancialGrowthDto>.Success(new PrincipalFinancialGrowthDto(
            normalizedPeriod,
            fromMonth,
            toMonth,
            totalFee,
            totalSalaries,
            totalExpenses,
            netProfit,
            marginPct,
            series,
            categoryBreakdown));
    }

    private static (string Period, DateOnly FromMonth, DateOnly ToMonth) ResolvePeriodBounds(string? period, DateOnly today)
    {
        var currentMonthStart = new DateOnly(today.Year, today.Month, 1);
        var p = (period ?? "6m").Trim().ToLowerInvariant();

        if (p == "fy")
        {
            int fyStartYear = today.Month >= 4 ? today.Year : today.Year - 1;
            var fyStart = new DateOnly(fyStartYear, 4, 1);
            var fyEnd = new DateOnly(fyStartYear + 1, 3, 1);
            return ("fy", fyStart, fyEnd);
        }

        if (p == "12m")
        {
            return ("12m", currentMonthStart.AddMonths(-11), currentMonthStart);
        }

        return ("6m", currentMonthStart.AddMonths(-5), currentMonthStart);
    }
}
