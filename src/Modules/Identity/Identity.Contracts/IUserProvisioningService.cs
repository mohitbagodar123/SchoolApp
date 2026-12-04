using School.SharedKernel.Primitives;

namespace School.Identity.Contracts;

public record ProvisionedPrincipalDto(
    Guid UserId,
    Guid MembershipId,
    string Email,
    string Mobile,
    string TemporaryPassword);

public record ProvisionStaffAccountRequest(
    Guid TenantId,
    Guid StaffId,
    string Email,
    string Mobile,
    string Role,
    string? TemporaryPassword = null,
    bool MustChangePassword = true,
    bool OverwriteExistingPassword = false);

public record ProvisionStaffAccountResult(
    Guid UserId,
    Guid MembershipId,
    string Email,
    string? TemporaryPassword,
    bool MustChangePassword,
    bool ExistingAccountLinked);

public interface IUserProvisioningService
{
    Task<Result<ProvisionedPrincipalDto>> ProvisionSchoolPrincipalAsync(
        Guid tenantId,
        string email,
        string mobile,
        string? temporaryPassword = null,
        CancellationToken cancellationToken = default);

    Task<Result<ProvisionedPrincipalDto>> ResetSchoolPrincipalPasswordAsync(
        Guid tenantId,
        string? temporaryPassword = null,
        CancellationToken cancellationToken = default);

    Task<Result<ProvisionStaffAccountResult>> ProvisionOrResetStaffAsync(
        ProvisionStaffAccountRequest request,
        CancellationToken cancellationToken = default);

    Task SuspendStaffMembershipAsync(
        Guid tenantId,
        Guid staffId,
        CancellationToken cancellationToken = default);
}
