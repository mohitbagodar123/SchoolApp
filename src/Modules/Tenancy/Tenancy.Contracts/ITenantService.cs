using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Contracts;

public interface ITenantService
{
    Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
