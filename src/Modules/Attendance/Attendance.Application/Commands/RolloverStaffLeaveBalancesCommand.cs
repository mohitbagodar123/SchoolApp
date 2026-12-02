using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Common;
using School.Attendance.Domain.Entities;
using School.Attendance.Domain.Enums;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Attendance.Application.Commands;

public record LeaveRolloverResultDto(
    int TargetYear,
    int StaffProcessed,
    int BalancesCreated);

public record RolloverStaffLeaveBalancesCommand(
    int SourceYear,
    int TargetYear,
    decimal DefaultCasualDays = 12m,
    decimal DefaultSickDays = 10m,
    decimal DefaultEarnedDays = 15m,
    decimal MaxEarnedCarryForward = 15m) : ICommand<LeaveRolloverResultDto>;

public class RolloverStaffLeaveBalancesCommandHandler : ICommandHandler<RolloverStaffLeaveBalancesCommand, LeaveRolloverResultDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStaffDirectory _staffDirectory;

    public RolloverStaffLeaveBalancesCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<LeaveRolloverResultDto>> HandleAsync(
        RolloverStaffLeaveBalancesCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<LeaveRolloverResultDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (command.TargetYear <= command.SourceYear)
        {
            return Result<LeaveRolloverResultDto>.Failure(Error.Validation("INVALID_YEAR", "Target year must be greater than source year."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staffList = await _staffDirectory.GetActiveStaffAsync(tenantId, null, cancellationToken);

        var sourceBalances = await _db.StaffLeaveBalances
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.Year == command.SourceYear)
            .ToListAsync(cancellationToken);

        var existingTarget = await _db.StaffLeaveBalances
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.Year == command.TargetYear)
            .Select(b => new { b.StaffId, b.LeaveType })
            .ToListAsync(cancellationToken);

        var existingSet = existingTarget.Select(x => (x.StaffId, x.LeaveType)).ToHashSet();
        int created = 0;

        foreach (var staff in staffList)
        {
            if (!existingSet.Contains((staff.Id, StaffLeaveType.Casual)))
            {
                _db.StaffLeaveBalances.Add(StaffLeaveBalance.Create(tenantId, staff.Id, command.TargetYear, StaffLeaveType.Casual, command.DefaultCasualDays));
                created++;
            }

            if (!existingSet.Contains((staff.Id, StaffLeaveType.Sick)))
            {
                _db.StaffLeaveBalances.Add(StaffLeaveBalance.Create(tenantId, staff.Id, command.TargetYear, StaffLeaveType.Sick, command.DefaultSickDays));
                created++;
            }

            if (!existingSet.Contains((staff.Id, StaffLeaveType.Earned)))
            {
                var prevEarned = sourceBalances.FirstOrDefault(b => b.StaffId == staff.Id && b.LeaveType == StaffLeaveType.Earned);
                var carryForward = prevEarned is null ? 0m : Math.Min(command.MaxEarnedCarryForward, prevEarned.RemainingDays);
                _db.StaffLeaveBalances.Add(StaffLeaveBalance.Create(tenantId, staff.Id, command.TargetYear, StaffLeaveType.Earned, command.DefaultEarnedDays + carryForward));
                created++;
            }
        }

        if (created > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result<LeaveRolloverResultDto>.Success(new LeaveRolloverResultDto(command.TargetYear, staffList.Count, created));
    }
}
