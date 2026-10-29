using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Contracts;

public interface ITenantService
{
    Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken cancellationToken = default);
    Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, int? smsMonthlyCap, CancellationToken cancellationToken = default);
    Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken cancellationToken = default);
    Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken cancellationToken = default);
}
