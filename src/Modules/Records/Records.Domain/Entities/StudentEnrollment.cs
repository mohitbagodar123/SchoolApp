using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public class StudentEnrollment : TenantEntity
{
    public Guid StudentId { get; set; }
    public Guid AcademicYearId { get; set; }
    public Guid ClassRoomId { get; set; }
    public Guid SectionId { get; set; }
    public string? RollNumber { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Status { get; set; } = "Active"; // Active, Promoted, Transferred, Completed

    public Student? Student { get; set; }

    public void EndEnrollment(string finalStatus, DateOnly endDate)
    {
        Status = finalStatus;
        EndDate = endDate;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
