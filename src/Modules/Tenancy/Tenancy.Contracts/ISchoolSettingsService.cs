using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Contracts;

public interface ISchoolSettingsService
{
    Task<SchoolSettingsDto?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<StaffAttendanceSettingsDto> GetStaffAttendanceSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
