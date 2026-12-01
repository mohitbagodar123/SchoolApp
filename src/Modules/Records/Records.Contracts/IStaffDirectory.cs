using School.Records.Contracts.DTOs;

namespace School.Records.Contracts;

public interface IStaffDirectory
{
    Task<List<StaffDto>> GetActiveStaffAsync(Guid tenantId, string? role = null, CancellationToken cancellationToken = default);
}
