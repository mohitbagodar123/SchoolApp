using School.SharedKernel.Primitives;

namespace School.Academics.Domain.Entities;

public class MarkEntryVersion : TenantEntity
{
    protected MarkEntryVersion() { }

    public Guid MarkEntryId { get; private set; }
    public Guid MarkSheetId { get; private set; }
    public Guid StudentId { get; private set; }
    public int VersionNumber { get; private set; }
    public decimal? MarksObtained { get; private set; }
    public bool IsAbsent { get; private set; }
    public bool IsExempt { get; private set; }
    public Guid ChangedByUserId { get; private set; }
    public string ChangedByRole { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;

    public static MarkEntryVersion Create(
        Guid tenantId,
        Guid markEntryId,
        Guid markSheetId,
        Guid studentId,
        int versionNumber,
        decimal? marksObtained,
        bool isAbsent,
        bool isExempt,
        Guid changedByUserId,
        string changedByRole,
        string reason)
    {
        return new MarkEntryVersion
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            MarkEntryId = markEntryId,
            MarkSheetId = markSheetId,
            StudentId = studentId,
            VersionNumber = versionNumber,
            MarksObtained = marksObtained,
            IsAbsent = isAbsent,
            IsExempt = isExempt,
            ChangedByUserId = changedByUserId,
            ChangedByRole = changedByRole,
            Reason = reason.Trim(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }
}
