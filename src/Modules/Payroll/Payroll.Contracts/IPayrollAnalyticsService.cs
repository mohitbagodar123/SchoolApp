namespace School.Payroll.Contracts;

public record MonthlyPayrollTotalDto(
    int Year,
    int Month,
    decimal TotalNetPay,
    decimal TotalGrossPay);

public interface IPayrollAnalyticsService
{
    Task<List<MonthlyPayrollTotalDto>> GetMonthlyTotalsAsync(
        Guid tenantId,
        DateOnly fromMonth,
        DateOnly toMonth,
        CancellationToken cancellationToken = default);
}
