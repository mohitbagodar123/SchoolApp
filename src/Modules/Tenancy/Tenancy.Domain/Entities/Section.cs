using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class Section : TenantEntity
{
    public Guid ClassRoomId { get; set; }
    public string Name { get; set; } = string.Empty; // e.g. "A", "B", "Rose"
    public string? RoomNumber { get; set; }
    public int Capacity { get; set; } = 40;

    public ClassRoom? ClassRoom { get; set; }
}
