using School.SharedKernel.Primitives;

namespace School.Academics.Domain.Entities;

public class MarkEntry : TenantEntity
{
    private readonly List<MarkEntryVersion> _versions = [];

    protected MarkEntry() { }

    public Guid MarkSheetId { get; private set; }
    public Guid StudentId { get; private set; }
    public decimal? MarksObtained { get; private set; }
    public bool IsAbsent { get; private set; }
    public bool IsExempt { get; private set; }
    public string? Remarks { get; private set; }
    public int Version { get; private set; } = 1;

    public MarkSheet MarkSheet { get; private set; } = null!;
    public IReadOnlyCollection<MarkEntryVersion> Versions => _versions.AsReadOnly();

    public static MarkEntry Create(
        Guid tenantId,
        Guid markSheetId,
        Guid studentId,
        decimal? marksObtained = null,
        bool isAbsent = false,
        bool isExempt = false,
        string? remarks = null)
    {
        return new MarkEntry
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            MarkSheetId = markSheetId,
            StudentId = studentId,
            MarksObtained = isAbsent || isExempt ? null : marksObtained,
            IsAbsent = isAbsent,
            IsExempt = isExempt,
            Remarks = remarks?.Trim(),
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Update(
        decimal? marksObtained,
        bool isAbsent,
        bool isExempt,
        string? remarks,
        int baseVersion,
        Guid userId)
    {
        if (baseVersion != Version)
        {
            throw new InvalidOperationException($"Marks concurrency conflict for student {StudentId}: client base version {baseVersion} does not match server version {Version}.");
        }

        MarksObtained = isAbsent || isExempt ? null : marksObtained;
        IsAbsent = isAbsent;
        IsExempt = isExempt;
        Remarks = remarks?.Trim();
        Version++;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void AddVersionSnapshot(MarkEntryVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        _versions.Add(version);
    }
}
