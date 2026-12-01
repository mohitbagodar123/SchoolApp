using School.Attendance.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Attendance.Domain.Entities;

/// <summary>
/// Represents a parent/guardian prior leave application for a student (LV-001 to LV-003).
/// Approved leave dates auto-populate morning attendance as Leave and suppress absence alerts.
/// </summary>
public class LeaveRequest : TenantEntity
{
    protected LeaveRequest() { }

    public Guid StudentId { get; private set; }
    public Guid SectionId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public LeaveCategory Category { get; private set; } = LeaveCategory.Other;
    public string Reason { get; private set; } = string.Empty;
    public string? AttachmentUrl { get; private set; }
    public LeaveStatus Status { get; private set; } = LeaveStatus.Pending;
    public Guid RequestedByUserId { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecisionNotes { get; private set; }

    public static LeaveRequest Create(
        Guid tenantId,
        Guid studentId,
        Guid sectionId,
        DateOnly startDate,
        DateOnly endDate,
        LeaveCategory category,
        string reason,
        Guid requestedByUserId,
        string? attachmentUrl = null)
    {
        if (endDate < startDate)
        {
            throw new ArgumentException("End date must be on or after start date.", nameof(endDate));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required when applying for student leave.", nameof(reason));
        }

        var now = DateTimeOffset.UtcNow;
        return new LeaveRequest
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StudentId = studentId,
            SectionId = sectionId,
            StartDate = startDate,
            EndDate = endDate,
            Category = category,
            Reason = reason.Trim(),
            AttachmentUrl = string.IsNullOrWhiteSpace(attachmentUrl) ? null : attachmentUrl.Trim(),
            Status = LeaveStatus.Pending,
            RequestedByUserId = requestedByUserId,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public bool CoversDate(DateOnly date) =>
        Status == LeaveStatus.Approved && date >= StartDate && date <= EndDate;

    public void Approve(Guid actorUserId, string? notes, DateTimeOffset decidedAt)
    {
        EnsurePending();
        Status = LeaveStatus.Approved;
        DecidedByUserId = actorUserId;
        DecidedAt = decidedAt;
        DecisionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedAt = decidedAt;
    }

    public void Reject(Guid actorUserId, string? notes, DateTimeOffset decidedAt)
    {
        EnsurePending();
        Status = LeaveStatus.Rejected;
        DecidedByUserId = actorUserId;
        DecidedAt = decidedAt;
        DecisionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedAt = decidedAt;
    }

    public void Cancel(DateTimeOffset cancelledAt)
    {
        EnsurePending();
        Status = LeaveStatus.Cancelled;
        UpdatedAt = cancelledAt;
    }

    private void EnsurePending()
    {
        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot update leave request with status '{Status}'.");
        }
    }
}
