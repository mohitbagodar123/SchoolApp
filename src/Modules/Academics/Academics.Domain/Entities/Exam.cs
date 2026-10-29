using School.Academics.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Academics.Domain.Entities;

public class Exam : TenantEntity
{
    private readonly List<ExamSubject> _subjects = [];

    protected Exam() { }

    public Guid AcademicYearId { get; private set; }
    public Guid? TermId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public ExamStatus Status { get; private set; } = ExamStatus.Draft;

    public IReadOnlyCollection<ExamSubject> Subjects => _subjects.AsReadOnly();

    public static Exam Create(
        Guid tenantId,
        Guid academicYearId,
        Guid? termId,
        string name,
        string code,
        DateOnly startDate,
        DateOnly endDate)
    {
        return new Exam
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            AcademicYearId = academicYearId,
            TermId = termId,
            Name = name.Trim(),
            Code = code.Trim().ToUpperInvariant(),
            StartDate = startDate,
            EndDate = endDate,
            Status = ExamStatus.Draft,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void AddSubject(ExamSubject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        _subjects.Add(subject);
    }

    public void Schedule()
    {
        Status = ExamStatus.Scheduled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Complete()
    {
        Status = ExamStatus.Completed;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Publish()
    {
        Status = ExamStatus.Published;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
