using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class ClassSubject : TenantEntity
{
    public Guid ClassRoomId { get; set; }
    public Guid SubjectId { get; set; }
    public bool IsElective { get; set; }
    public int DisplayOrder { get; set; }

    public ClassRoom? ClassRoom { get; set; }
    public Subject? Subject { get; set; }
}
