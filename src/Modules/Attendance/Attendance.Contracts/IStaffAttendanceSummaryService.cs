using School.Attendance.Contracts.DTOs;

namespace School.Attendance.Contracts;

public interface IStaffAttendanceSummaryService
{
    Task<List<StaffMonthlyAttendanceSummaryDto>> GetMonthlySummaryAsync(
        Guid tenantId,
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
