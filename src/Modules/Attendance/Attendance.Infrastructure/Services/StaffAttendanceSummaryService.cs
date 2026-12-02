using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Common;
using School.Attendance.Contracts;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Enums;
using School.Records.Contracts;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Contracts;

namespace School.Attendance.Infrastructure.Services;

public class StaffAttendanceSummaryService : IStaffAttendanceSummaryService
{
    private readonly IAttendanceDbContext _db;
    private readonly IStaffDirectory _staffDirectory;
    private readonly ISchoolSettingsService _settingsService;
    private readonly ISystemScope _systemScope;

    public StaffAttendanceSummaryService(
        IAttendanceDbContext db,
        IStaffDirectory staffDirectory,
        ISchoolSettingsService settingsService,
        ISystemScope systemScope)
    {
        _db = db;
        _staffDirectory = staffDirectory;
        _settingsService = settingsService;
        _systemScope = systemScope;
    }

    public async Task<List<StaffMonthlyAttendanceSummaryDto>> GetMonthlySummaryAsync(
        Guid tenantId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin($"StaffAttendanceSummaryService.GetMonthlySummaryAsync: tenant={tenantId}, {year}-{month}");

        var calendarDays = DateTime.DaysInMonth(year, month);
        var start = new DateOnly(year, month, 1);
        var end = new DateOnly(year, month, calendarDays);

        var settings = await _settingsService.GetStaffAttendanceSettingsAsync(tenantId, cancellationToken);
        var weeklyOffs = settings.WeeklyOffDays.ToHashSet();

        var holidays = await _db.SchoolHolidays
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(h => h.TenantId == tenantId && h.Date >= start && h.Date <= end)
            .ToDictionaryAsync(h => h.Date, cancellationToken);

        var workingDates = new List<DateOnly>();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            if (weeklyOffs.Contains(d.DayOfWeek))
            {
                continue;
            }

            if (holidays.TryGetValue(d, out var holiday) && holiday.IsPaidHoliday)
            {
                continue;
            }

            workingDates.Add(d);
        }

        var workingDaysCount = workingDates.Count;
        var staffList = await _staffDirectory.GetActiveStaffAsync(tenantId, null, cancellationToken);

        var records = await _db.StaffAttendanceRecords
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.Date >= start && r.Date <= end)
            .ToListAsync(cancellationToken);

        var approvedLeaves = await _db.StaffLeaveRequests
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.Status == LeaveStatus.Approved && l.StartDate <= end && l.EndDate >= start)
            .ToListAsync(cancellationToken);

        var recordsByStaff = records.GroupBy(r => r.StaffId).ToDictionary(g => g.Key, g => g.ToDictionary(r => r.Date));
        var leavesByStaff = approvedLeaves.GroupBy(l => l.StaffId).ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<StaffMonthlyAttendanceSummaryDto>();
        foreach (var staff in staffList)
        {
            recordsByStaff.TryGetValue(staff.Id, out var staffRecords);
            leavesByStaff.TryGetValue(staff.Id, out var staffLeaves);

            int presentDays = 0, lateCount = 0, halfDays = 0, absentDays = 0, onDutyDays = 0, pendingDays = 0;
            decimal paidLeaveDays = 0m, unpaidLeaveDays = 0m;

            foreach (var d in workingDates)
            {
                if (staffRecords is not null && staffRecords.TryGetValue(d, out var rec))
                {
                    switch (rec.Status)
                    {
                        case StaffAttendanceStatus.Present:
                            presentDays++;
                            break;
                        case StaffAttendanceStatus.OnDuty:
                            onDutyDays++;
                            break;
                        case StaffAttendanceStatus.Late:
                            lateCount++;
                            presentDays++;
                            break;
                        case StaffAttendanceStatus.HalfDay:
                            halfDays++;
                            break;
                        case StaffAttendanceStatus.PendingVerification:
                            pendingDays++;
                            break;
                        case StaffAttendanceStatus.OnLeave:
                            var matchingLeave = staffLeaves?.FirstOrDefault(l => l.StartDate <= d && l.EndDate >= d);
                            if (matchingLeave?.LeaveType == StaffLeaveType.UnpaidLop)
                            {
                                unpaidLeaveDays += matchingLeave.IsHalfDay ? 0.5m : 1m;
                            }
                            else
                            {
                                paidLeaveDays += matchingLeave?.IsHalfDay == true ? 0.5m : 1m;
                            }
                            break;
                        case StaffAttendanceStatus.Absent:
                            absentDays++;
                            break;
                    }
                }
                else
                {
                    absentDays++;
                }
            }

            result.Add(new StaffMonthlyAttendanceSummaryDto(
                staff.Id,
                calendarDays,
                workingDaysCount,
                presentDays,
                lateCount,
                halfDays,
                paidLeaveDays,
                unpaidLeaveDays,
                absentDays,
                onDutyDays,
                pendingDays));
        }

        return result;
    }
}
