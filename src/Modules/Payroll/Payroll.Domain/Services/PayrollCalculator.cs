namespace School.Payroll.Domain.Services;

public record PayrollCalculationInput(
    decimal GrossSalary,
    decimal FixedDeductions,
    string DayBasis,
    int CalendarDays,
    int WorkingDays,
    int PresentDays,
    int LateCount,
    int LatesPerHalfDayDeduction,
    int HalfDays,
    decimal PaidLeaveDays,
    decimal UnpaidLeaveDays,
    int AbsentDays,
    int OnDutyDays);

public record PayrollCalculationResult(
    int LateConvertedHalfDays,
    decimal TotalLopDays,
    decimal PayableDays,
    decimal DailyRate,
    decimal LopDeduction,
    decimal NetPayable);

public static class PayrollCalculator
{
    public static PayrollCalculationResult Calculate(PayrollCalculationInput input)
    {
        var basisDays = input.DayBasis switch
        {
            "Fixed30" => 30,
            "WorkingDays" => Math.Max(1, input.WorkingDays),
            _ => Math.Max(1, input.CalendarDays)
        };

        var dailyRate = Math.Round(input.GrossSalary / basisDays, 2, MidpointRounding.AwayFromZero);

        var lateHalfDays = input.LatesPerHalfDayDeduction > 0
            ? input.LateCount / input.LatesPerHalfDayDeduction
            : 0;

        var totalLopDays = input.AbsentDays + input.UnpaidLeaveDays + ((input.HalfDays + lateHalfDays) * 0.5m);
        totalLopDays = Math.Min(totalLopDays, basisDays);

        var payableDays = Math.Max(0, basisDays - totalLopDays);
        var lopDeduction = Math.Round(dailyRate * totalLopDays, 2, MidpointRounding.AwayFromZero);

        var net = Math.Max(0, Math.Round(input.GrossSalary - lopDeduction - input.FixedDeductions, 2, MidpointRounding.AwayFromZero));

        return new PayrollCalculationResult(
            lateHalfDays,
            totalLopDays,
            payableDays,
            dailyRate,
            lopDeduction,
            net);
    }
}
