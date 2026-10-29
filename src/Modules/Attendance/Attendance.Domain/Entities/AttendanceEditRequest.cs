using School.Attendance.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

public class AttendanceEditRequest : TenantEntity
{
    protected AttendanceEditRequest() { }

    public Guid SessionId { get; private set; }
    public Guid EntryId { get; private set; }
    public Guid StudentId { get; private set; }
    public AttendanceStatus ProposedStatus { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public EditRequestStatus Status { get; private set; } = EditRequestStatus.Pending;
    public Guid RequestedByUserId { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecisionNotes { get; private set; }

    public static AttendanceEditRequest Create(
        Guid tenantId,
        Guid sessionId,
        Guid entryId,
        Guid studentId,
        AttendanceStatus proposedStatus,
        string reason,
        Guid requestedByUserId)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required when requesting an attendance edit.", nameof(reason));
        }

        return new AttendanceEditRequest
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            SessionId = sessionId,
            EntryId = entryId,
            StudentId = studentId,
            ProposedStatus = proposedStatus,
            Reason = reason.Trim(),
            Status = EditRequestStatus.Pending,
            RequestedByUserId = requestedByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Approve(Guid adminUserId, string? notes, DateTimeOffset at)
    {
        if (Status != EditRequestStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot approve an edit request with status '{Status}'.");
        }

        Status = EditRequestStatus.Approved;
        DecidedByUserId = adminUserId;
        DecidedAt = at;
        DecisionNotes = notes?.Trim();
        UpdatedAt = at;
    }

    public void Reject(Guid adminUserId, string? notes, DateTimeOffset at)
    {
        if (Status != EditRequestStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot reject an edit request with status '{Status}'.");
        }

        Status = EditRequestStatus.Rejected;
        DecidedByUserId = adminUserId;
        DecidedAt = at;
        DecisionNotes = notes?.Trim();
        UpdatedAt = at;
    }
}
