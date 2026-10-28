using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class AcademicTerm : TenantEntity
{
    public Guid AcademicYearId { get; set; }
    public string Name { get; set; } = string.Empty; // e.g. "Term 1", "Semester 1"
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public AcademicYear? AcademicYear { get; set; }
}
