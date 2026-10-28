namespace School.Identity.Contracts;

public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? TenantId { get; }
    string? Role { get; }
    Guid? MembershipId { get; }
    Guid? DeviceId { get; }
    int? PermissionVersion { get; }
    bool IsAuthenticated { get; }
}
