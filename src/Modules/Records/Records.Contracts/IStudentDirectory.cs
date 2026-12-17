using School.Records.Contracts.DTOs;

namespace School.Records.Contracts;

public interface IStudentDirectory
{
    Task<StudentSummaryDto?> GetStudentByIdAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default);
    Task<List<StudentSummaryDto>> GetStudentsBySectionAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default);
    Task<List<StudentSummaryDto>> GetStudentsByClassAsync(Guid tenantId, Guid classRoomId, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<StudentSummaryDto>());
    Task<int> GetActiveStudentCountAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<Dictionary<Guid, int>> GetActiveStudentCountsByTenantAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new Dictionary<Guid, int>());
    Task<int> GetActiveStaffCountAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<Dictionary<Guid, HashSet<Guid>>> GetStudentElectiveSubjectIdsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> studentIds,
        Guid? academicYearId = null,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new Dictionary<Guid, HashSet<Guid>>());
}
