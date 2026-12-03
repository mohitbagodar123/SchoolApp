using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Identity.Domain.Entities;

public class Membership : Entity, ITenantOwned
{
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public string Role { get; set; } = string.Empty; // Admin, Teacher, Parent, Student
    public string Status { get; set; } = MembershipStatus.Active;
    public Guid? StaffId { get; set; }
    public Guid? StudentId { get; set; }
    public Guid? GuardianId { get; set; }

    public bool IsActive => Status == MembershipStatus.Active;
}

public static class MembershipRoles
{
    public const string SchoolAdmin = "SchoolAdmin";
    public const string Principal = "Principal";
    public const string Teacher = "Teacher";
    public const string Parent = "Parent";
    public const string Student = "Student";
    public const string SuperAdmin = "SuperAdmin";
}

public static class MembershipStatus
{
    public const string Active = "Active";
    public const string Suspended = "Suspended";
    public const string Pending = "Pending";
}
