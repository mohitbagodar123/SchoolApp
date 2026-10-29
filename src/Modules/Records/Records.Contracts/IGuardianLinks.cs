using School.Records.Contracts.DTOs;

namespace School.Records.Contracts;

public interface IGuardianLinks
{
    Task<List<LinkedStudentDto>> GetLinkedStudentsForGuardianMobileAsync(Guid tenantId, string mobile, CancellationToken cancellationToken = default);
    Task<bool> HasServiceConsentAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default);
    Task<List<GuardianLinkDto>> GetGuardiansForStudentAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default);
}
