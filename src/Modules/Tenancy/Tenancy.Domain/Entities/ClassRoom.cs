using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class ClassRoom : TenantEntity
{
    public string Name { get; set; } = string.Empty; // e.g. "Class 1", "Class 10"
    public int DisplayOrder { get; set; }

    public ICollection<Section> Sections { get; set; } = new List<Section>();
}
