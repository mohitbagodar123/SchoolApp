using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class Subject : TenantEntity
{
    public string Name { get; set; } = string.Empty; // e.g. "Mathematics", "Science"
    public string Code { get; set; } = string.Empty; // e.g. "MATH-101"
    public bool IsElective { get; set; }
}
