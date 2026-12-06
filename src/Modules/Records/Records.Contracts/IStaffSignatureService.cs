namespace School.Records.Contracts;

public record StaffSignatureBytes(Guid StaffId, string FullName, byte[] SignatureBytes);

public interface IStaffSignatureService
{
    Task<StaffSignatureBytes?> GetClassTeacherSignatureAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default);
    Task<byte[]?> GetStaffSignatureBytesAsync(Guid tenantId, Guid staffId, CancellationToken cancellationToken = default);
    Task<string> SaveStaffSignatureAsync(Guid tenantId, Guid staffId, Stream fileStream, string fileName, CancellationToken cancellationToken = default);
    Task DeleteStaffSignatureAsync(Guid tenantId, Guid staffId, CancellationToken cancellationToken = default);
    Task<Guid?> ResolveCurrentStaffIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
