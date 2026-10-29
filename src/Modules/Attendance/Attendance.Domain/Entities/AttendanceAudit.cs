using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public class AttendanceAudit : TenantEntity
{
    protected AttendanceAudit() { }

    public Guid EntryId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid StudentId { get; private set; }
    public string? OldStatus { get; private set; }
    public string NewStatus { get; private set; } = string.Empty;
    public Guid ChangedByUserId { get; private set; }
    public string ChangedByRole { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;
    public Guid? ClientOpId { get; private set; }

    public static AttendanceAudit Create(
        Guid tenantId,
        Guid entryId,
        Guid sessionId,
        Guid studentId,
        string? oldStatus,
        string newStatus,
        Guid changedByUserId,
        string changedByRole,
        string reason,
        Guid? clientOpId = null)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
        {
            throw new ArgumentException("Audit reason is mandatory and must be at least 5 characters.", nameof(reason));
        }

        return new AttendanceAudit
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            EntryId = entryId,
            SessionId = sessionId,
            StudentId = studentId,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedByUserId = changedByUserId,
            ChangedByRole = changedByRole,
            Reason = reason.Trim(),
            ClientOpId = clientOpId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }
}
