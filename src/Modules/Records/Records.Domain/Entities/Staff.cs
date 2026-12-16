using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public class Staff : TenantEntity
{
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Role { get; set; } = "Teacher"; // Teacher, Principal, Admin, Accountant
    public string? Designation { get; set; }
    public string? PhotoUrl { get; set; }
    public string? SignaturePath { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<TeachingAssignment> TeachingAssignments { get; set; } = new List<TeachingAssignment>();

    public string FullName => $"{FirstName} {LastName}".Trim();

    public void UpdateProfile(
        string employeeCode,
        string firstName,
        string lastName,
        string email,
        string mobile,
        string role,
        string? designation,
        string? photoUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employeeCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobile);
        ArgumentException.ThrowIfNullOrWhiteSpace(role);

        EmployeeCode = employeeCode.Trim().ToUpperInvariant();
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email.Trim().ToLowerInvariant();
        Mobile = mobile.Trim();
        Role = role.Trim();
        Designation = string.IsNullOrWhiteSpace(designation) ? null : designation.Trim();
        if (photoUrl is not null)
        {
            PhotoUrl = string.IsNullOrWhiteSpace(photoUrl) ? null : photoUrl.Trim();
        }
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SoftDelete()
    {
        DeletedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public class TeachingAssignment : TenantEntity
{
    public Guid StaffId { get; set; }
    public Guid SectionId { get; set; }
    public Guid? SubjectId { get; set; }
    public bool IsClassTeacher { get; set; }

    public Staff? Staff { get; set; }
}
