using Microsoft.EntityFrameworkCore;
using School.Attendance.Domain.Entities;

namespace School.Attendance.Application.Common;

public interface IAttendanceDbContext
{
    DbSet<AttendanceSession> Sessions { get; }
    DbSet<AttendanceEntry> Entries { get; }
    DbSet<AttendanceAudit> Audits { get; }
    DbSet<AttendanceEditRequest> EditRequests { get; }
    DbSet<LeaveRequest> LeaveRequests { get; }
    DbSet<ProcessedSyncOp> ProcessedSyncOps { get; }
    DbSet<StaffAttendanceRecord> StaffAttendanceRecords { get; }
    DbSet<StaffAttendanceOverrideRequest> StaffAttendanceOverrideRequests { get; }
    DbSet<StaffLeaveRequest> StaffLeaveRequests { get; }
    DbSet<StaffLeaveBalance> StaffLeaveBalances { get; }
    DbSet<SchoolHoliday> SchoolHolidays { get; }
    DbSet<SchoolEvent> SchoolEvents { get; }

    Task<long> NextSyncSeqAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
