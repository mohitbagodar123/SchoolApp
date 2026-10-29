using School.Academics.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Academics.Domain.Entities;

public class MarkSheet : TenantEntity
{
    private readonly List<MarkEntry> _entries = [];

    protected MarkSheet() { }

    public Guid ExamSubjectId { get; private set; }
    public Guid SectionId { get; private set; }
    public MarkSheetStatus Status { get; private set; } = MarkSheetStatus.Draft;
    public int Version { get; private set; } = 1;

    public Guid? SubmittedByUserId { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public Guid? PublishedByUserId { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public Guid? ReopenedByUserId { get; private set; }
    public DateTimeOffset? ReopenedAt { get; private set; }
    public string? ReopenReason { get; private set; }

    public IReadOnlyCollection<MarkEntry> Entries => _entries.AsReadOnly();

    public static MarkSheet Create(
        Guid tenantId,
        Guid examSubjectId,
        Guid sectionId)
    {
        return new MarkSheet
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            ExamSubjectId = examSubjectId,
            SectionId = sectionId,
            Status = MarkSheetStatus.Draft,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void AddEntry(MarkEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entries.Add(entry);
    }

    public void Submit(Guid userId, DateTimeOffset at)
    {
        if (Status != MarkSheetStatus.Draft)
        {
            throw new InvalidOperationException($"Cannot submit mark sheet with status '{Status}'. Only Draft sheets can be submitted.");
        }

        Status = MarkSheetStatus.Submitted;
        SubmittedByUserId = userId;
        SubmittedAt = at;
        UpdatedAt = at;
    }

    public void Approve(Guid userId, DateTimeOffset at)
    {
        if (Status != MarkSheetStatus.Submitted)
        {
            throw new InvalidOperationException($"Cannot approve mark sheet with status '{Status}'. Only Submitted sheets can be approved.");
        }

        Status = MarkSheetStatus.Approved;
        ApprovedByUserId = userId;
        ApprovedAt = at;
        UpdatedAt = at;
    }

    public void Publish(Guid userId, DateTimeOffset at)
    {
        if (Status != MarkSheetStatus.Approved)
        {
            throw new InvalidOperationException($"Cannot publish mark sheet with status '{Status}'. Only Approved sheets can be published.");
        }

        Status = MarkSheetStatus.Published;
        PublishedByUserId = userId;
        PublishedAt = at;
        UpdatedAt = at;
    }

    public void Reopen(Guid adminUserId, string reason, DateTimeOffset at)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
        {
            throw new ArgumentException("Reopening a mark sheet requires a mandatory reason of at least 5 characters.", nameof(reason));
        }

        if (Status == MarkSheetStatus.Draft)
        {
            throw new InvalidOperationException("Mark sheet is already in Draft status.");
        }

        Status = MarkSheetStatus.Draft;
        Version++;
        ReopenedByUserId = adminUserId;
        ReopenedAt = at;
        ReopenReason = reason.Trim();
        UpdatedAt = at;
    }
}
