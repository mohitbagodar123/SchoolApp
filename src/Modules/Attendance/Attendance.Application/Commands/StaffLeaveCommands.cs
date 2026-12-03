using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Common;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Entities;
using School.Attendance.Domain.Enums;
using School.Identity.Contracts;
using School.Messaging.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Attendance.Application.Commands;

public record SubmitStaffLeaveCommand(
    DateOnly StartDate,
    DateOnly EndDate,
    string LeaveType,
    bool IsHalfDay,
    string Reason) : ICommand<StaffLeaveRequestDto>;

public class SubmitStaffLeaveCommandHandler : ICommandHandler<SubmitStaffLeaveCommand, StaffLeaveRequestDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory _userDirectory;
    private readonly IStaffDirectory _staffDirectory;
    private readonly IMessagingService? _messagingService;

    public SubmitStaffLeaveCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory userDirectory,
        IStaffDirectory staffDirectory,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _staffDirectory = staffDirectory;
        _messagingService = messagingService;
    }

    public async Task<Result<StaffLeaveRequestDto>> HandleAsync(
        SubmitStaffLeaveCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (!Enum.TryParse<StaffLeaveType>(command.LeaveType, true, out var leaveType))
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.Validation("INVALID_LEAVE_TYPE", "Invalid staff leave type."));
        }

        if (command.EndDate < command.StartDate)
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.Validation("INVALID_DATE_RANGE", "End date must be on or after start date."));
        }

        if (command.IsHalfDay && command.EndDate != command.StartDate)
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.Validation("INVALID_HALF_DAY", "Half-day leave must be for a single date."));
        }

        if (string.IsNullOrWhiteSpace(command.Reason))
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.Validation("REASON_REQUIRED", "Reason is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staff = await StaffIdentityResolver.ResolveCurrentStaffAsync(tenantId, _currentUser, _userDirectory, _staffDirectory, cancellationToken);
        if (staff is null)
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff profile not found."));
        }

        var req = StaffLeaveRequest.Create(
            tenantId,
            staff.Id,
            command.StartDate,
            command.EndDate,
            leaveType,
            command.IsHalfDay,
            command.Reason,
            _currentUser.UserId ?? Guid.Empty);

        _db.StaffLeaveRequests.Add(req);
        await _db.SaveChangesAsync(cancellationToken);

        if (_messagingService is not null)
        {
            var title = $"Staff {req.LeaveType} Leave Request";
            var body = $"{staff.FullName} submitted a {req.LeaveType} leave request ({req.StartDate:dd MMM} - {req.EndDate:dd MMM}).";
            var metadata = new Dictionary<string, string>
            {
                ["staffLeaveId"] = req.Id.ToString(),
                ["staffId"] = req.StaffId.ToString(),
                ["leaveType"] = req.LeaveType.ToString()
            };

            await _messagingService.SendRoleNotificationAsync(
                tenantId,
                "Principal",
                title,
                body,
                type: "LeaveUpdate",
                targetRoute: "/staff-board",
                metadata: metadata,
                cancellationToken: cancellationToken);

            await _messagingService.SendRoleNotificationAsync(
                tenantId,
                "SchoolAdmin",
                title,
                body,
                type: "LeaveUpdate",
                targetRoute: "/staff-board",
                metadata: metadata,
                cancellationToken: cancellationToken);
        }

        return Result<StaffLeaveRequestDto>.Success(new StaffLeaveRequestDto(
            req.Id,
            req.StaffId,
            staff.FullName,
            staff.EmployeeCode,
            req.StartDate,
            req.EndDate,
            req.LeaveType.ToString(),
            req.IsHalfDay,
            req.CalculateRequestedDays(),
            req.Reason,
            req.Status.ToString(),
            req.CreatedAt,
            req.DecisionNotes));
    }
}

public record DecideStaffLeaveCommand(
    Guid LeaveRequestId,
    bool Approve,
    string? Notes) : ICommand<StaffLeaveRequestDto>;

public class DecideStaffLeaveCommandHandler : ICommandHandler<DecideStaffLeaveCommand, StaffLeaveRequestDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffDirectory _staffDirectory;

    public DecideStaffLeaveCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<StaffLeaveRequestDto>> HandleAsync(
        DecideStaffLeaveCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var req = await _db.StaffLeaveRequests
            .FirstOrDefaultAsync(l => l.TenantId == tenantId && l.Id == command.LeaveRequestId, cancellationToken);

        if (req is null)
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.NotFound("LEAVE_NOT_FOUND", "Staff leave request not found."));
        }

        if (req.Status != LeaveStatus.Pending)
        {
            return Result<StaffLeaveRequestDto>.Failure(Error.Conflict("ALREADY_DECIDED", "Leave request is already decided."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        if (command.Approve)
        {
            req.Approve(userId, command.Notes);

            if (req.LeaveType != StaffLeaveType.UnpaidLop)
            {
                var balance = await _db.StaffLeaveBalances
                    .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.StaffId == req.StaffId && b.Year == req.StartDate.Year && b.LeaveType == req.LeaveType, cancellationToken);

                if (balance is null)
                {
                    balance = StaffLeaveBalance.Create(tenantId, req.StaffId, req.StartDate.Year, req.LeaveType, 12);
                    _db.StaffLeaveBalances.Add(balance);
                }

                balance.Consume(req.CalculateRequestedDays());
            }

            var targetStatus = req.IsHalfDay ? StaffAttendanceStatus.HalfDay : StaffAttendanceStatus.OnLeave;
            for (var day = req.StartDate; day <= req.EndDate; day = day.AddDays(1))
            {
                var existing = await _db.StaffAttendanceRecords
                    .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.StaffId == req.StaffId && r.Date == day, cancellationToken);

                if (existing is null)
                {
                    _db.StaffAttendanceRecords.Add(StaffAttendanceRecord.CreateManualOrLeave(
                        tenantId, req.StaffId, day, targetStatus, $"Approved {req.LeaveType} leave: {req.Reason}", userId));
                }
                else
                {
                    existing.UpdateStatusManually(targetStatus, $"Approved {req.LeaveType} leave: {req.Reason}", userId);
                }
            }
        }
        else
        {
            req.Reject(userId, command.Notes);
        }

        await _db.SaveChangesAsync(cancellationToken);

        var staff = await _staffDirectory.GetByIdAsync(tenantId, req.StaffId, cancellationToken);
        return Result<StaffLeaveRequestDto>.Success(new StaffLeaveRequestDto(
            req.Id,
            req.StaffId,
            staff?.FullName ?? string.Empty,
            staff?.EmployeeCode ?? string.Empty,
            req.StartDate,
            req.EndDate,
            req.LeaveType.ToString(),
            req.IsHalfDay,
            req.CalculateRequestedDays(),
            req.Reason,
            req.Status.ToString(),
            req.CreatedAt,
            req.DecisionNotes));
    }
}

public record UpsertSchoolHolidayCommand(DateOnly Date, string Name, bool IsPaidHoliday) : ICommand<SchoolHolidayDto>;

public class UpsertSchoolHolidayCommandHandler : ICommandHandler<UpsertSchoolHolidayCommand, SchoolHolidayDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public UpsertSchoolHolidayCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<SchoolHolidayDto>> HandleAsync(
        UpsertSchoolHolidayCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<SchoolHolidayDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (string.IsNullOrWhiteSpace(command.Name))
        {
            return Result<SchoolHolidayDto>.Failure(Error.Validation("NAME_REQUIRED", "Holiday name is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var existing = await _db.SchoolHolidays
            .FirstOrDefaultAsync(h => h.TenantId == tenantId && h.Date == command.Date, cancellationToken);

        if (existing is not null)
        {
            return Result<SchoolHolidayDto>.Failure(Error.Conflict("HOLIDAY_EXISTS", $"A holiday already exists for {command.Date:yyyy-MM-dd}."));
        }

        var holiday = SchoolHoliday.Create(tenantId, command.Date, command.Name, command.IsPaidHoliday, _currentUser.UserId);
        _db.SchoolHolidays.Add(holiday);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<SchoolHolidayDto>.Success(new SchoolHolidayDto(holiday.Id, holiday.Date, holiday.Name, holiday.IsPaidHoliday));
    }
}
