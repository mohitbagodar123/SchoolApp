using School.Records.Contracts.DTOs;

namespace School.Records.Contracts;

public interface IStudentDirectory
{
    Task<StudentSummaryDto?> GetStudentByIdAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default);
    Task<List<StudentSummaryDto>> GetStudentsBySectionAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default);
    Task<int> GetActiveStudentCountAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<int> GetActiveStaffCountAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
