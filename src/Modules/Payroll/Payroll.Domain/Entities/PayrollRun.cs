using School.SharedKernel.Primitives;

namespace School.Payroll.Domain.Entities;

public enum PayrollRunStatus
{
    Draft = 1,
    Finalized = 2
}

public class PayrollRun : TenantEntity
{
    protected PayrollRun() { }

    public int Year { get; private set; }
    public int Month { get; private set; }
    public PayrollRunStatus Status { get; private set; } = PayrollRunStatus.Draft;
    public string DayBasis { get; private set; } = "CalendarDays";
    public int TotalStaffCount { get; private set; }
    public decimal TotalGrossPay { get; private set; }
    public decimal TotalDeductions { get; private set; }
    public decimal TotalNetPay { get; private set; }
    public Guid? FinalizedByUserId { get; private set; }
    public DateTimeOffset? FinalizedAt { get; private set; }

    public ICollection<PayrollLineItem> LineItems { get; private set; } = new List<PayrollLineItem>();

    public static PayrollRun CreateDraft(Guid tenantId, int year, int month, string dayBasis, Guid? createdBy = null)
    {
        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");
        }

        var now = DateTimeOffset.UtcNow;
        return new PayrollRun
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Year = year,
            Month = month,
            Status = PayrollRunStatus.Draft,
            DayBasis = dayBasis,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };
    }

    public void RecalculateTotals(IEnumerable<PayrollLineItem> items)
    {
        var list = items.ToList();
        TotalStaffCount = list.Count;
        TotalGrossPay = list.Sum(i => i.GrossSalary);
        TotalDeductions = list.Sum(i => i.LopDeduction + i.FixedDeductions);
        TotalNetPay = list.Sum(i => i.NetPayable);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void FinalizeRun(Guid finalizedByUserId)
    {
        if (Status == PayrollRunStatus.Finalized)
        {
            throw new InvalidOperationException("Payroll run is already finalized.");
        }

        Status = PayrollRunStatus.Finalized;
        FinalizedByUserId = finalizedByUserId;
        FinalizedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public class PayrollLineItem : TenantEntity
{
    protected PayrollLineItem() { }

    public Guid PayrollRunId { get; private set; }
    public Guid StaffId { get; private set; }
    public string StaffName { get; private set; } = string.Empty;
    public string EmployeeCode { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;

    public int CalendarDays { get; private set; }
    public int WorkingDays { get; private set; }
    public int PresentDays { get; private set; }
    public int LateCount { get; private set; }
    public int LateConvertedHalfDays { get; private set; }
    public int HalfDays { get; private set; }
    public decimal PaidLeaveDays { get; private set; }
    public decimal UnpaidLopDays { get; private set; }
    public int AbsentDays { get; private set; }
    public int OnDutyDays { get; private set; }
    public decimal PayableDays { get; private set; }

    public decimal BasicSalary { get; private set; }
    public decimal HraAmount { get; private set; }
    public decimal OtherAllowances { get; private set; }
    public decimal GrossSalary { get; private set; }
    public decimal DailyRate { get; private set; }
    public decimal LopDeduction { get; private set; }
    public decimal FixedDeductions { get; private set; }
    public decimal ManualAdjustment { get; private set; }
    public string? AdjustmentReason { get; private set; }
    public decimal NetPayable { get; private set; }

    public PayrollRun? PayrollRun { get; private set; }

    public static PayrollLineItem Create(
        Guid tenantId,
        Guid payrollRunId,
        Guid staffId,
        string staffName,
        string employeeCode,
        string role,
        int calendarDays,
        int workingDays,
        int presentDays,
        int lateCount,
        int lateConvertedHalfDays,
        int halfDays,
        decimal paidLeaveDays,
        decimal unpaidLopDays,
        int absentDays,
        int onDutyDays,
        decimal payableDays,
        decimal basicSalary,
        decimal hraAmount,
        decimal otherAllowances,
        decimal grossSalary,
        decimal dailyRate,
        decimal lopDeduction,
        decimal fixedDeductions,
        decimal netPayable)
    {
        var now = DateTimeOffset.UtcNow;
        return new PayrollLineItem
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            PayrollRunId = payrollRunId,
            StaffId = staffId,
            StaffName = staffName,
            EmployeeCode = employeeCode,
            Role = role,
            CalendarDays = calendarDays,
            WorkingDays = workingDays,
            PresentDays = presentDays,
            LateCount = lateCount,
            LateConvertedHalfDays = lateConvertedHalfDays,
            HalfDays = halfDays,
            PaidLeaveDays = paidLeaveDays,
            UnpaidLopDays = unpaidLopDays,
            AbsentDays = absentDays,
            OnDutyDays = onDutyDays,
            PayableDays = payableDays,
            BasicSalary = basicSalary,
            HraAmount = hraAmount,
            OtherAllowances = otherAllowances,
            GrossSalary = grossSalary,
            DailyRate = dailyRate,
            LopDeduction = lopDeduction,
            FixedDeductions = fixedDeductions,
            ManualAdjustment = 0,
            NetPayable = netPayable,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void ApplyAdjustment(decimal adjustment, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ManualAdjustment = adjustment;
        AdjustmentReason = reason.Trim();
        NetPayable = Math.Max(0, Math.Round(GrossSalary - LopDeduction - FixedDeductions + ManualAdjustment, 2, MidpointRounding.AwayFromZero));
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
