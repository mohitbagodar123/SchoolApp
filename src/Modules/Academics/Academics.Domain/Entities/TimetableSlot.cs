namespace School.Academics.Domain.Entities;

public class TimetableSlot
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid AcademicYearId { get; set; }
    public Guid ClassRoomId { get; set; }
    public Guid SectionId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public int PeriodNumber { get; set; }
    public string StartTime { get; set; } = "08:30";
    public string EndTime { get; set; } = "09:15";
    public Guid SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string SubjectCode { get; set; } = string.Empty;
    public Guid TeacherStaffId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
