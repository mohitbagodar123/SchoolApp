namespace School.Tenancy.Contracts;

public record SchoolSignatureSlotDto(
    string Role,
    bool IsConfigured,
    string? SignatoryName,
    string? ImageUrl);

public record SchoolSignaturesDto(
    Guid TenantId,
    SchoolSignatureSlotDto Principal,
    SchoolSignatureSlotDto Seal,
    SchoolSignatureSlotDto ExamController,
    SchoolSignatureSlotDto AuthorizedSignatory);

public record SchoolSignatureBytes(
    byte[]? PrincipalSignature,
    string? PrincipalName,
    byte[]? SchoolSeal,
    byte[]? ExamControllerSignature,
    string? ExamControllerName,
    byte[]? AuthorizedSignatory,
    string? AuthorizedSignatoryName);

public interface ISchoolSignatureService
{
    Task<SchoolSignaturesDto> GetSignaturesAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<SchoolSignatureBytes> GetSignatureBytesAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<SchoolSignaturesDto> SaveSignatureAsync(
        Guid tenantId,
        string role,
        Stream fileStream,
        string fileName,
        string? signatoryName,
        CancellationToken cancellationToken = default);
    Task<byte[]?> GetRoleImageBytesAsync(Guid tenantId, string role, CancellationToken cancellationToken = default);
    Task<SchoolSignaturesDto> DeleteSignatureAsync(Guid tenantId, string role, CancellationToken cancellationToken = default);
}
