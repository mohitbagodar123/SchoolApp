using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public class Student : TenantEntity
{
    public string AdmissionNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = "Male"; // Male, Female, Other
    public Guid CurrentClassRoomId { get; set; }
    public Guid CurrentSectionId { get; set; }
    public string? RollNumber { get; set; }
    public string? PhotoUrl { get; set; }
    public string? Address { get; set; }
    public string? PreviousSchool { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<GuardianStudentLink> GuardianLinks { get; set; } = new List<GuardianStudentLink>();
    public ICollection<StudentEnrollment> Enrollments { get; set; } = new List<StudentEnrollment>();
    public StudentSensitiveInfo? SensitiveInfo { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public void SoftDelete()
    {
        IsActive = false;
        DeletedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Restore()
    {
        IsActive = true;
        DeletedAt = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void AssignSection(Guid classRoomId, Guid sectionId, string? rollNumber)
    {
        CurrentClassRoomId = classRoomId;
        CurrentSectionId = sectionId;
        RollNumber = rollNumber?.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateProfile(
        string firstName,
        string lastName,
        DateOnly dob,
        string gender,
        string? address,
        string? previousSchool,
        string? photoUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        DateOfBirth = dob;
        Gender = gender;
        Address = address?.Trim();
        PreviousSchool = previousSchool?.Trim();
        PhotoUrl = photoUrl?.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
