using School.Attendance.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public class AttendanceEntry : TenantEntity
{
    protected AttendanceEntry() { }

    public Guid SessionId { get; private set; }
    public Guid StudentId { get; private set; }
    public AttendanceStatus Status { get; private set; } = AttendanceStatus.Present;
    public string? Remarks { get; private set; }
    public DateTimeOffset ClientMarkedAt { get; private set; }
    public long SyncSeq { get; private set; }

    public AttendanceSession Session { get; private set; } = null!;

    public static AttendanceEntry Create(
        Guid tenantId,
        Guid sessionId,
        Guid studentId,
        AttendanceStatus status,
        string? remarks,
        DateTimeOffset clientMarkedAt,
        long syncSeq,
        Guid? createdBy = null)
    {
        return new AttendanceEntry
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            SessionId = sessionId,
            StudentId = studentId,
            Status = status,
            Remarks = remarks?.Trim(),
            ClientMarkedAt = clientMarkedAt,
            SyncSeq = syncSeq,
            CreatedBy = createdBy,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void UpdateStatus(
        AttendanceStatus newStatus,
        string? remarks,
        DateTimeOffset clientMarkedAt,
        long syncSeq,
        Guid? updatedBy = null)
    {
        Status = newStatus;
        Remarks = remarks?.Trim();
        ClientMarkedAt = clientMarkedAt;
        SyncSeq = syncSeq;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
