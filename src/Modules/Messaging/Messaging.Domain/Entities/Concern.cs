using School.Messaging.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Messaging.Domain.Entities;

public class Concern : TenantEntity
{
    private readonly List<ConcernMessage> _messages = [];

    protected Concern() { }

    public Guid OperationId { get; private set; }
    public string TicketNumber { get; private set; } = string.Empty;
    public Guid SubmittedByUserId { get; private set; }
    public Guid? StudentId { get; private set; }
    public Guid? SectionId { get; private set; }
    public ConcernRecipientType RecipientType { get; private set; } = ConcernRecipientType.ClassTeacher;
    public Guid? AssignedStaffUserId { get; private set; }
    public ConcernCategory Category { get; private set; } = ConcernCategory.Other;
    public ConcernPriority Priority { get; private set; } = ConcernPriority.Normal;
    public ConcernStatus Status { get; private set; } = ConcernStatus.Open;
    public string Subject { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsAnonymous { get; private set; }
    public bool IsEscalated { get; private set; }
    public DateTimeOffset? EscalatedAt { get; private set; }
    public string? EscalationReason { get; private set; }
    public bool CallbackRequested { get; private set; }
    public CallbackMode? CallbackMode { get; private set; }
    public string? PreferredCallbackSlot { get; private set; }
    public DateTimeOffset? CallbackScheduledAt { get; private set; }
    public string? CallbackNotes { get; private set; }
    public List<string> AttachmentUrls { get; private set; } = [];
    public DateTimeOffset? FirstStaffReplyAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    public IReadOnlyCollection<ConcernMessage> Messages => _messages.AsReadOnly();

    public static Concern Create(
        Guid tenantId,
        Guid operationId,
        string ticketNumber,
        Guid submittedByUserId,
        ConcernRecipientType recipientType,
        ConcernCategory category,
        ConcernPriority priority,
        string subject,
        string description,
        Guid? studentId = null,
        Guid? sectionId = null,
        Guid? assignedStaffUserId = null,
        bool isAnonymous = false,
        bool callbackRequested = false,
        CallbackMode? callbackMode = null,
        string? preferredCallbackSlot = null,
        List<string>? attachmentUrls = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ticketNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        var now = DateTimeOffset.UtcNow;
        var concern = new Concern
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            OperationId = operationId == Guid.Empty ? Guid.CreateVersion7() : operationId,
            TicketNumber = ticketNumber.Trim(),
            SubmittedByUserId = submittedByUserId,
            StudentId = isAnonymous ? null : studentId,
            SectionId = sectionId,
            RecipientType = recipientType,
            AssignedStaffUserId = assignedStaffUserId,
            Category = category,
            Priority = priority,
            Status = ConcernStatus.Open,
            Subject = subject.Trim(),
            Description = description.Trim(),
            IsAnonymous = isAnonymous,
            CallbackRequested = callbackRequested,
            CallbackMode = callbackRequested ? (callbackMode ?? Enums.CallbackMode.PhoneCall) : null,
            PreferredCallbackSlot = callbackRequested && !string.IsNullOrWhiteSpace(preferredCallbackSlot)
                ? preferredCallbackSlot.Trim()
                : null,
            AttachmentUrls = attachmentUrls ?? [],
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = submittedByUserId
        };

        return concern;
    }

    public void AddMessage(ConcernMessage message, bool isStaffReply)
    {
        ArgumentNullException.ThrowIfNull(message);
        _messages.Add(message);
        var now = DateTimeOffset.UtcNow;

        if (isStaffReply && !message.IsInternalNote && !message.IsSystemEvent)
        {
            FirstStaffReplyAt ??= now;
            if (Status == ConcernStatus.Open)
            {
                Status = ConcernStatus.InProgress;
            }
        }

        UpdatedAt = now;
    }

    public void EscalateToPrincipal(Guid? principalUserId, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var now = DateTimeOffset.UtcNow;

        RecipientType = ConcernRecipientType.Principal;
        if (principalUserId.HasValue && principalUserId.Value != Guid.Empty)
        {
            AssignedStaffUserId = principalUserId;
        }

        IsEscalated = true;
        EscalatedAt = now;
        EscalationReason = reason.Trim();
        Priority = ConcernPriority.Urgent;
        if (Status == ConcernStatus.Open)
        {
            Status = ConcernStatus.InProgress;
        }
        UpdatedAt = now;
    }

    public void ScheduleCallback(DateTimeOffset scheduledAt, CallbackMode? mode, string? notes)
    {
        var now = DateTimeOffset.UtcNow;
        CallbackRequested = true;
        CallbackScheduledAt = scheduledAt;
        if (mode.HasValue)
        {
            CallbackMode = mode.Value;
        }
        CallbackNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (Status == ConcernStatus.Open)
        {
            Status = ConcernStatus.InProgress;
        }
        UpdatedAt = now;
    }

    public void MarkInProgress()
    {
        if (Status == ConcernStatus.Closed)
        {
            throw new InvalidOperationException("Closed concerns cannot be moved back to InProgress.");
        }

        Status = ConcernStatus.InProgress;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Resolve()
    {
        if (Status == ConcernStatus.Closed)
        {
            throw new InvalidOperationException("Closed concerns cannot be resolved again.");
        }

        var now = DateTimeOffset.UtcNow;
        Status = ConcernStatus.Resolved;
        ResolvedAt = now;
        UpdatedAt = now;
    }

    public void Close()
    {
        var now = DateTimeOffset.UtcNow;
        Status = ConcernStatus.Closed;
        ClosedAt = now;
        UpdatedAt = now;
    }

    public void Reopen(DateTimeOffset now)
    {
        if (Status != ConcernStatus.Resolved)
        {
            throw new InvalidOperationException("Only resolved concerns can be reopened.");
        }

        if (ResolvedAt.HasValue && ResolvedAt.Value < now.AddDays(-7))
        {
            throw new InvalidOperationException("Resolved concerns can only be reopened within 7 days.");
        }

        Status = ConcernStatus.InProgress;
        ResolvedAt = null;
        UpdatedAt = now;
    }
}
