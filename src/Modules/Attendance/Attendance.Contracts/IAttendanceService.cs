using School.Attendance.Contracts.DTOs;

namespace School.Attendance.Contracts;

public interface IAttendanceService
{
    Task<StudentAttendanceSummaryDto?> GetStudentAttendanceSummaryAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default);

    Task<List<MissingAttendanceSectionDto>> GetMissingAttendanceSectionsAsync(Guid tenantId, DateOnly date, int? period = null, CancellationToken cancellationToken = default);

    Task<DailyAttendanceSummaryDto> GetDailyAttendanceSummaryAsync(Guid tenantId, DateOnly date, CancellationToken cancellationToken = default);

    Task<List<DailyAttendanceTrendPointDto>> GetAttendanceTrendAsync(Guid tenantId, DateOnly endDate, int days = 6, CancellationToken cancellationToken = default);

    Task<ClassAttendanceReportDto?> GetClassAttendanceReportAsync(Guid tenantId, Guid sectionId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
}
