using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public class Guardian : TenantEntity
{
    public string Mobile { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<GuardianStudentLink> StudentLinks { get; set; } = new List<GuardianStudentLink>();

    public string FullName => $"{FirstName} {LastName}".Trim();

    public void SoftDelete()
    {
        DeletedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public class GuardianStudentLink : TenantEntity
{
    public Guid GuardianId { get; set; }
    public Guid StudentId { get; set; }
    public string Relationship { get; set; } = "Father"; // Father, Mother, Legal Guardian
    public bool IsPrimaryContact { get; set; } = true;
    public bool CanPickUp { get; set; } = true;

    public Guardian? Guardian { get; set; }
    public Student? Student { get; set; }
}
