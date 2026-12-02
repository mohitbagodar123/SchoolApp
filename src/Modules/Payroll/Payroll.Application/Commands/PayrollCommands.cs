using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Attendance.Contracts;
using School.Identity.Contracts;
using School.Payroll.Application.Common;
using School.Payroll.Contracts.DTOs;
using School.Payroll.Domain.Entities;
using School.Payroll.Domain.Services;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Payroll.Application.Commands;

public record UpsertStaffSalaryStructureCommand(
    Guid StaffId,
    DateOnly EffectiveFrom,
    decimal BasicSalary,
    decimal HraAmount,
    decimal OtherAllowances,
    decimal PfDeduction,
    decimal ProfessionalTax,
    decimal TdsDeduction,
    decimal OtherDeductions,
    string? BankAccountLast4,
    string? IfscCode) : ICommand<StaffSalaryStructureDto>;

public class UpsertStaffSalaryStructureCommandValidator : AbstractValidator<UpsertStaffSalaryStructureCommand>
{
    public UpsertStaffSalaryStructureCommandValidator()
    {
        RuleFor(x => x.StaffId).NotEmpty();
        RuleFor(x => x.BasicSalary).GreaterThanOrEqualTo(0);
        RuleFor(x => x.HraAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.OtherAllowances).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PfDeduction).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ProfessionalTax).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TdsDeduction).GreaterThanOrEqualTo(0);
        RuleFor(x => x.OtherDeductions).GreaterThanOrEqualTo(0);
    }
}

public class UpsertStaffSalaryStructureCommandHandler : ICommandHandler<UpsertStaffSalaryStructureCommand, StaffSalaryStructureDto>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffDirectory _staffDirectory;

    public UpsertStaffSalaryStructureCommandHandler(
        IPayrollDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<StaffSalaryStructureDto>> HandleAsync(
        UpsertStaffSalaryStructureCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffSalaryStructureDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staff = await _staffDirectory.GetByIdAsync(tenantId, command.StaffId, cancellationToken);
        if (staff is null)
        {
            return Result<StaffSalaryStructureDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff member not found."));
        }

        var structure = await _db.SalaryStructures
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.StaffId == command.StaffId && s.IsActive, cancellationToken);

        if (structure is null)
        {
            structure = StaffSalaryStructure.Create(
                tenantId, command.StaffId, command.EffectiveFrom,
                command.BasicSalary, command.HraAmount, command.OtherAllowances,
                command.PfDeduction, command.ProfessionalTax, command.TdsDeduction, command.OtherDeductions,
                command.BankAccountLast4, command.IfscCode, _currentUser.UserId);
            _db.SalaryStructures.Add(structure);
        }
        else
        {
            structure.Update(
                command.EffectiveFrom,
                command.BasicSalary, command.HraAmount, command.OtherAllowances,
                command.PfDeduction, command.ProfessionalTax, command.TdsDeduction, command.OtherDeductions,
                command.BankAccountLast4, command.IfscCode);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Result<StaffSalaryStructureDto>.Success(new StaffSalaryStructureDto(
            structure.Id, structure.StaffId, staff.FullName, staff.EmployeeCode, staff.Role,
            structure.EffectiveFrom, structure.BasicSalary, structure.HraAmount, structure.OtherAllowances,
            structure.GrossSalary, structure.PfDeduction, structure.ProfessionalTax, structure.TdsDeduction,
            structure.OtherDeductions, structure.TotalFixedDeductions, structure.BankAccountLast4, structure.IfscCode));
    }
}

public record GeneratePayrollRunCommand(int Year, int Month) : ICommand<PayrollRunDetailDto>;

public class GeneratePayrollRunCommandHandler : ICommandHandler<GeneratePayrollRunCommand, PayrollRunDetailDto>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffDirectory _staffDirectory;
    private readonly IStaffAttendanceSummaryService _attendanceSummaryService;
    private readonly ISchoolSettingsService _settingsService;
    private readonly ILogger<GeneratePayrollRunCommandHandler> _logger;

    public GeneratePayrollRunCommandHandler(
        IPayrollDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStaffDirectory staffDirectory,
        IStaffAttendanceSummaryService attendanceSummaryService,
        ISchoolSettingsService settingsService,
        ILogger<GeneratePayrollRunCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _staffDirectory = staffDirectory;
        _attendanceSummaryService = attendanceSummaryService;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task<Result<PayrollRunDetailDto>> HandleAsync(
        GeneratePayrollRunCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<PayrollRunDetailDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (command.Month is < 1 or > 12)
        {
            return Result<PayrollRunDetailDto>.Failure(Error.Validation("INVALID_MONTH", "Month must be between 1 and 12."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var existingRun = await _db.PayrollRuns
            .Include(r => r.LineItems)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Year == command.Year && r.Month == command.Month, cancellationToken);

        if (existingRun is not null && existingRun.Status == PayrollRunStatus.Finalized)
        {
            return Result<PayrollRunDetailDto>.Failure(Error.Conflict("PAYROLL_FINALIZED", "Payroll for this month is already finalized and locked."));
        }

        var settings = await _settingsService.GetStaffAttendanceSettingsAsync(tenantId, cancellationToken);
        var staffList = await _staffDirectory.GetActiveStaffAsync(tenantId, null, cancellationToken);
        var structures = await _db.SalaryStructures
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.IsActive)
            .ToDictionaryAsync(s => s.StaffId, cancellationToken);

        var summaries = (await _attendanceSummaryService.GetMonthlySummaryAsync(tenantId, command.Year, command.Month, cancellationToken))
            .ToDictionary(s => s.StaffId);

        if (existingRun is not null)
        {
            _db.PayrollLineItems.RemoveRange(existingRun.LineItems);
            existingRun.LineItems.Clear();
        }
        else
        {
            existingRun = PayrollRun.CreateDraft(tenantId, command.Year, command.Month, settings.PayrollDayBasis, _currentUser.UserId);
            _db.PayrollRuns.Add(existingRun);
        }

        var newItems = new List<PayrollLineItem>();
        foreach (var staff in staffList)
        {
            if (!structures.TryGetValue(staff.Id, out var salary))
            {
                continue;
            }

            summaries.TryGetValue(staff.Id, out var att);
            var calendarDays = att?.CalendarDays ?? DateTime.DaysInMonth(command.Year, command.Month);
            var workingDays = att?.WorkingDays ?? calendarDays;
            var presentDays = att?.PresentDays ?? 0;
            var lateCount = att?.LateCount ?? 0;
            var halfDays = att?.HalfDays ?? 0;
            var paidLeaveDays = att?.PaidLeaveDays ?? 0m;
            var unpaidLeaveDays = att?.UnpaidLeaveDays ?? 0m;
            var absentDays = att?.AbsentDays ?? 0;
            var onDutyDays = att?.OnDutyDays ?? 0;

            var calc = PayrollCalculator.Calculate(new PayrollCalculationInput(
                salary.GrossSalary,
                salary.TotalFixedDeductions,
                settings.PayrollDayBasis,
                calendarDays,
                workingDays,
                presentDays,
                lateCount,
                settings.LatesPerHalfDayDeduction,
                halfDays,
                paidLeaveDays,
                unpaidLeaveDays,
                absentDays,
                onDutyDays));

            var item = PayrollLineItem.Create(
                tenantId,
                existingRun.Id,
                staff.Id,
                staff.FullName,
                staff.EmployeeCode,
                staff.Role,
                calendarDays,
                workingDays,
                presentDays,
                lateCount,
                calc.LateConvertedHalfDays,
                halfDays,
                paidLeaveDays,
                unpaidLeaveDays,
                absentDays,
                onDutyDays,
                calc.PayableDays,
                salary.BasicSalary,
                salary.HraAmount,
                salary.OtherAllowances,
                salary.GrossSalary,
                calc.DailyRate,
                calc.LopDeduction,
                salary.TotalFixedDeductions,
                calc.NetPayable);

            newItems.Add(item);
            _db.PayrollLineItems.Add(item);
        }

        existingRun.RecalculateTotals(newItems);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Generated draft payroll run {RunId} for {Year}-{Month} ({Count} staff).", existingRun.Id, command.Year, command.Month, newItems.Count);

        return Result<PayrollRunDetailDto>.Success(MapRunDetail(existingRun, newItems));
    }

    internal static PayrollRunDetailDto MapRunDetail(PayrollRun run, IEnumerable<PayrollLineItem> items) =>
        new(
            new PayrollRunSummaryDto(
                run.Id, run.Year, run.Month, run.Status.ToString(), run.DayBasis,
                run.TotalStaffCount, run.TotalGrossPay, run.TotalDeductions, run.TotalNetPay,
                run.FinalizedAt, run.CreatedAt),
            items.OrderBy(i => i.StaffName).Select(i => new PayrollLineItemDto(
                i.Id, i.StaffId, i.StaffName, i.EmployeeCode, i.Role,
                i.CalendarDays, i.WorkingDays, i.PresentDays, i.LateCount,
                i.LateConvertedHalfDays, i.HalfDays, i.PaidLeaveDays, i.UnpaidLopDays,
                i.AbsentDays, i.OnDutyDays, i.PayableDays, i.BasicSalary,
                i.HraAmount, i.OtherAllowances, i.GrossSalary, i.DailyRate,
                i.LopDeduction, i.FixedDeductions, i.ManualAdjustment,
                i.AdjustmentReason, i.NetPayable)).ToList());
}

public record AdjustPayrollLineItemCommand(
    Guid PayrollRunId,
    Guid LineItemId,
    decimal Adjustment,
    string Reason) : ICommand<PayrollLineItemDto>;

public class AdjustPayrollLineItemCommandHandler : ICommandHandler<AdjustPayrollLineItemCommand, PayrollLineItemDto>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;

    public AdjustPayrollLineItemCommandHandler(IPayrollDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<PayrollLineItemDto>> HandleAsync(
        AdjustPayrollLineItemCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<PayrollLineItemDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (string.IsNullOrWhiteSpace(command.Reason))
        {
            return Result<PayrollLineItemDto>.Failure(Error.Validation("REASON_REQUIRED", "Adjustment reason is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var run = await _db.PayrollRuns
            .Include(r => r.LineItems)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == command.PayrollRunId, cancellationToken);

        if (run is null)
        {
            return Result<PayrollLineItemDto>.Failure(Error.NotFound("PAYROLL_NOT_FOUND", "Payroll run not found."));
        }

        if (run.Status == PayrollRunStatus.Finalized)
        {
            return Result<PayrollLineItemDto>.Failure(Error.Conflict("PAYROLL_FINALIZED", "Cannot adjust a finalized payroll run."));
        }

        var item = run.LineItems.FirstOrDefault(i => i.Id == command.LineItemId);
        if (item is null)
        {
            return Result<PayrollLineItemDto>.Failure(Error.NotFound("LINE_ITEM_NOT_FOUND", "Payroll line item not found."));
        }

        item.ApplyAdjustment(command.Adjustment, command.Reason);
        run.RecalculateTotals(run.LineItems);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<PayrollLineItemDto>.Success(new PayrollLineItemDto(
            item.Id, item.StaffId, item.StaffName, item.EmployeeCode, item.Role,
            item.CalendarDays, item.WorkingDays, item.PresentDays, item.LateCount,
            item.LateConvertedHalfDays, item.HalfDays, item.PaidLeaveDays, item.UnpaidLopDays,
            item.AbsentDays, item.OnDutyDays, item.PayableDays, item.BasicSalary,
            item.HraAmount, item.OtherAllowances, item.GrossSalary, item.DailyRate,
            item.LopDeduction, item.FixedDeductions, item.ManualAdjustment,
            item.AdjustmentReason, item.NetPayable));
    }
}

public record FinalizePayrollRunCommand(Guid PayrollRunId) : ICommand<PayrollRunSummaryDto>;

public class FinalizePayrollRunCommandHandler : ICommandHandler<FinalizePayrollRunCommand, PayrollRunSummaryDto>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;

    public FinalizePayrollRunCommandHandler(
        IPayrollDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
    }

    public async Task<Result<PayrollRunSummaryDto>> HandleAsync(
        FinalizePayrollRunCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<PayrollRunSummaryDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var run = await _db.PayrollRuns
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == command.PayrollRunId, cancellationToken);

        if (run is null)
        {
            return Result<PayrollRunSummaryDto>.Failure(Error.NotFound("PAYROLL_NOT_FOUND", "Payroll run not found."));
        }

        if (run.Status == PayrollRunStatus.Finalized)
        {
            return Result<PayrollRunSummaryDto>.Failure(Error.Conflict("ALREADY_FINALIZED", "Payroll run is already finalized."));
        }

        run.FinalizeRun(_currentUser.UserId ?? Guid.Empty);
        await _outboxWriter.EnqueueAsync(
            new PayrollRunFinalizedEvent(run.Id, run.Year, run.Month, run.TotalNetPay, run.TotalStaffCount),
            tenantId,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return Result<PayrollRunSummaryDto>.Success(new PayrollRunSummaryDto(
            run.Id, run.Year, run.Month, run.Status.ToString(), run.DayBasis,
            run.TotalStaffCount, run.TotalGrossPay, run.TotalDeductions, run.TotalNetPay,
            run.FinalizedAt, run.CreatedAt));
    }
}

public record PayrollRunFinalizedEvent(
    Guid PayrollRunId,
    int Year,
    int Month,
    decimal TotalNetPay,
    int TotalStaffCount);
