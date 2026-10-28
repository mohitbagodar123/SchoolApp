using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class AcademicYear : TenantEntity
{
    public string Name { get; set; } = string.Empty; // e.g. "2026-2027"
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsCurrent { get; set; }

    public ICollection<AcademicTerm> Terms { get; set; } = new List<AcademicTerm>();

    public void MarkAsCurrent()
    {
        IsCurrent = true;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkAsInactive()
    {
        IsCurrent = false;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
