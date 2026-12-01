using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Contracts;

public interface ISubjectDirectory
{
    Task<SubjectDto?> GetSubjectByIdAsync(Guid tenantId, Guid subjectId, CancellationToken cancellationToken = default);
    Task<List<SubjectDto>> GetSubjectsAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
