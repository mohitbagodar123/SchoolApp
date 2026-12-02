namespace School.Payroll.Contracts.DTOs;

public record StaffSalaryStructureDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    string EmployeeCode,
    string Role,
    DateOnly EffectiveFrom,
    decimal BasicSalary,
    decimal HraAmount,
    decimal OtherAllowances,
    decimal GrossSalary,
    decimal PfDeduction,
    decimal ProfessionalTax,
    decimal TdsDeduction,
    decimal OtherDeductions,
    decimal TotalFixedDeductions,
    string? BankAccountLast4,
    string? IfscCode);

public record PayrollLineItemDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    string EmployeeCode,
    string Role,
    int CalendarDays,
    int WorkingDays,
    int PresentDays,
    int LateCount,
    int LateConvertedHalfDays,
    int HalfDays,
    decimal PaidLeaveDays,
    decimal UnpaidLopDays,
    int AbsentDays,
    int OnDutyDays,
    decimal PayableDays,
    decimal BasicSalary,
    decimal HraAmount,
    decimal OtherAllowances,
    decimal GrossSalary,
    decimal DailyRate,
    decimal LopDeduction,
    decimal FixedDeductions,
    decimal ManualAdjustment,
    string? AdjustmentReason,
    decimal NetPayable);

public record PayrollRunSummaryDto(
    Guid Id,
    int Year,
    int Month,
    string Status,
    string DayBasis,
    int TotalStaffCount,
    decimal TotalGrossPay,
    decimal TotalDeductions,
    decimal TotalNetPay,
    DateTimeOffset? FinalizedAt,
    DateTimeOffset CreatedAt);

public record PayrollRunDetailDto(
    PayrollRunSummaryDto Summary,
    List<PayrollLineItemDto> LineItems);
