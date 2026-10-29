using School.SharedKernel.Primitives;

namespace School.Academics.Domain.Entities;

public class ExamSubject : TenantEntity
{
    protected ExamSubject() { }

    public Guid ExamId { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid ClassRoomId { get; private set; }
    public decimal MaxMarks { get; private set; } = 100m;
    public decimal PassingMarks { get; private set; } = 33m;
    public decimal Weightage { get; private set; } = 100m;
    public int DisplayOrder { get; private set; }

    public Exam Exam { get; private set; } = null!;

    public static ExamSubject Create(
        Guid tenantId,
        Guid examId,
        Guid subjectId,
        Guid classRoomId,
        decimal maxMarks,
        decimal passingMarks,
        decimal weightage = 100m,
        int displayOrder = 0)
    {
        if (maxMarks <= 0)
        {
            throw new ArgumentException("Max marks must be greater than zero.", nameof(maxMarks));
        }

        if (passingMarks < 0 || passingMarks > maxMarks)
        {
            throw new ArgumentException("Passing marks must be between 0 and max marks.", nameof(passingMarks));
        }

        return new ExamSubject
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            ExamId = examId,
            SubjectId = subjectId,
            ClassRoomId = classRoomId,
            MaxMarks = maxMarks,
            PassingMarks = passingMarks,
            Weightage = weightage,
            DisplayOrder = displayOrder,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }
}
