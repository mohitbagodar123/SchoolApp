namespace School.Academics.Domain.Entities;

public class TeacherSubstitution
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DateOnly Date { get; set; }
    public Guid? TimetableSlotId { get; set; }
    public Guid SectionId { get; set; }
    public int PeriodNumber { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public Guid OriginalTeacherStaffId { get; set; }
    public string OriginalTeacherName { get; set; } = string.Empty;
    public Guid SubstituteTeacherStaffId { get; set; }
    public string SubstituteTeacherName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Assigned"; // Assigned, Completed, Cancelled
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
