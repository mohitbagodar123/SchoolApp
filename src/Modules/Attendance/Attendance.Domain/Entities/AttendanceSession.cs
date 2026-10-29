using School.Attendance.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public class AttendanceSession : TenantEntity
{
    private readonly List<AttendanceEntry> _entries = [];

    // EF Core constructor
    protected AttendanceSession() { }

    public Guid AcademicYearId { get; private set; }
    public Guid SectionId { get; private set; }
    public DateOnly Date { get; private set; }
    public int? Period { get; private set; }
    public Guid TakenByStaffId { get; private set; }
    public AttendanceSessionStatus Status { get; private set; } = AttendanceSessionStatus.Draft;
    public DateTimeOffset? SubmittedAt { get; private set; }
    public Guid? SubmittedByUserId { get; private set; }

    public IReadOnlyCollection<AttendanceEntry> Entries => _entries.AsReadOnly();

    public static AttendanceSession Create(
        Guid tenantId,
        Guid academicYearId,
        Guid sectionId,
        DateOnly date,
        int? period,
        Guid takenByStaffId,
        Guid? createdBy = null)
    {
        return new AttendanceSession
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            AcademicYearId = academicYearId,
            SectionId = sectionId,
            Date = date,
            Period = period,
            TakenByStaffId = takenByStaffId,
            Status = AttendanceSessionStatus.Draft,
            CreatedBy = createdBy,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void AddEntry(AttendanceEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entries.Add(entry);
    }

    public void Submit(Guid submittedByUserId, DateTimeOffset submittedAt)
    {
        if (Status == AttendanceSessionStatus.Locked)
        {
            throw new InvalidOperationException("Cannot submit a locked attendance session.");
        }

        Status = AttendanceSessionStatus.Submitted;
        SubmittedByUserId = submittedByUserId;
        SubmittedAt = submittedAt;
        UpdatedAt = submittedAt;
    }

    public void Lock()
    {
        Status = AttendanceSessionStatus.Locked;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Unlock()
    {
        Status = AttendanceSessionStatus.Submitted;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
