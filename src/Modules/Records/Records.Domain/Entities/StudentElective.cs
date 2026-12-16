using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public class StudentElective : TenantEntity
{
    public Guid StudentId { get; set; }
    public Guid SubjectId { get; set; }
    public Guid AcademicYearId { get; set; }

    public Student? Student { get; set; }
}
