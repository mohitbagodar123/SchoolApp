using School.Records.Contracts.DTOs;

namespace School.Records.Contracts;

public interface IStaffDirectory
{
    Task<List<StaffDto>> GetActiveStaffAsync(Guid tenantId, string? role = null, CancellationToken cancellationToken = default);
    Task<StaffDto?> GetByIdAsync(Guid tenantId, Guid staffId, CancellationToken cancellationToken = default);
    Task<StaffDto?> GetStaffByUserMatchAsync(Guid tenantId, string? email, string? mobile, CancellationToken cancellationToken = default);
    Task<StaffDto?> GetClassTeacherForSectionAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default)
        => Task.FromResult<StaffDto?>(null);
}
