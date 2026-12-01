using School.SharedKernel.Primitives;

namespace School.Academics.Domain.Entities;

/// <summary>
/// Represents a daily homework/class diary assignment published for a section and subject (HW-001 to HW-004).
/// </summary>
public class HomeworkAssignment : TenantEntity
{
    private readonly List<HomeworkCompletion> _completions = [];

    protected HomeworkAssignment() { }

    public Guid SectionId { get; private set; }
    public Guid SubjectId { get; private set; }
    public string SubjectName { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Instructions { get; private set; } = string.Empty;
    public DateOnly AssignedDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public string? AttachmentUrl { get; private set; }
    public Guid PublishedByUserId { get; private set; }

    public IReadOnlyCollection<HomeworkCompletion> Completions => _completions.AsReadOnly();

    public static HomeworkAssignment Create(
        Guid tenantId,
        Guid sectionId,
        Guid subjectId,
        string subjectName,
        string title,
        string instructions,
        DateOnly assignedDate,
        DateOnly dueDate,
        Guid publishedByUserId,
        string? attachmentUrl = null)
    {
        if (dueDate < assignedDate)
        {
            throw new ArgumentException("Due date must be on or after assigned date.", nameof(dueDate));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Homework title is required.", nameof(title));
        }

        var now = DateTimeOffset.UtcNow;
        return new HomeworkAssignment
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            SectionId = sectionId,
            SubjectId = subjectId,
            SubjectName = string.IsNullOrWhiteSpace(subjectName) ? "General" : subjectName.Trim(),
            Title = title.Trim(),
            Instructions = instructions?.Trim() ?? string.Empty,
            AssignedDate = assignedDate,
            DueDate = dueDate,
            AttachmentUrl = string.IsNullOrWhiteSpace(attachmentUrl) ? null : attachmentUrl.Trim(),
            PublishedByUserId = publishedByUserId,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public HomeworkCompletion UpsertCompletion(Guid studentId, bool isCompleted, Guid markedByUserId, DateTimeOffset at)
    {
        var existing = _completions.FirstOrDefault(c => c.StudentId == studentId);
        if (existing is not null)
        {
            existing.UpdateStatus(isCompleted, markedByUserId, at);
            return existing;
        }

        var completion = HomeworkCompletion.Create(TenantId, Id, studentId, isCompleted, markedByUserId, at);
        _completions.Add(completion);
        return completion;
    }
}

/// <summary>
/// Tracks binary completion state (Done/Incomplete) per student for a homework assignment (HW-004).
/// </summary>
public class HomeworkCompletion : TenantEntity
{
    protected HomeworkCompletion() { }

    public Guid HomeworkAssignmentId { get; private set; }
    public Guid StudentId { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTimeOffset MarkedAt { get; private set; }
    public Guid MarkedByUserId { get; private set; }

    internal static HomeworkCompletion Create(
        Guid tenantId,
        Guid homeworkAssignmentId,
        Guid studentId,
        bool isCompleted,
        Guid markedByUserId,
        DateTimeOffset at)
    {
        return new HomeworkCompletion
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            HomeworkAssignmentId = homeworkAssignmentId,
            StudentId = studentId,
            IsCompleted = isCompleted,
            MarkedAt = at,
            MarkedByUserId = markedByUserId,
            CreatedAt = at,
            UpdatedAt = at
        };
    }

    public void UpdateStatus(bool isCompleted, Guid markedByUserId, DateTimeOffset at)
    {
        IsCompleted = isCompleted;
        MarkedByUserId = markedByUserId;
        MarkedAt = at;
        UpdatedAt = at;
    }
}
