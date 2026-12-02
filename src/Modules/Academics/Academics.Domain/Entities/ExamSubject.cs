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
    public DateOnly? ExamDate { get; private set; }
    public string? StartTime { get; private set; }
    public string? EndTime { get; private set; }
    public string? RoomNumber { get; private set; }

    public Exam Exam { get; private set; } = null!;

    public static ExamSubject Create(
        Guid tenantId,
        Guid examId,
        Guid subjectId,
        Guid classRoomId,
        decimal maxMarks,
        decimal passingMarks,
        decimal weightage = 100m,
        int displayOrder = 0,
        DateOnly? examDate = null,
        string? startTime = null,
        string? endTime = null,
        string? roomNumber = null)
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
            ExamDate = examDate,
            StartTime = string.IsNullOrWhiteSpace(startTime) ? null : startTime.Trim(),
            EndTime = string.IsNullOrWhiteSpace(endTime) ? null : endTime.Trim(),
            RoomNumber = string.IsNullOrWhiteSpace(roomNumber) ? null : roomNumber.Trim(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void UpdateDetails(
        Guid subjectId,
        Guid classRoomId,
        decimal maxMarks,
        decimal passingMarks,
        decimal weightage = 100m,
        int displayOrder = 0,
        DateOnly? examDate = null,
        string? startTime = null,
        string? endTime = null,
        string? roomNumber = null)
    {
        if (maxMarks <= 0)
        {
            throw new ArgumentException("Max marks must be greater than zero.", nameof(maxMarks));
        }

        if (passingMarks < 0 || passingMarks > maxMarks)
        {
            throw new ArgumentException("Passing marks must be between 0 and max marks.", nameof(passingMarks));
        }

        SubjectId = subjectId;
        ClassRoomId = classRoomId;
        MaxMarks = maxMarks;
        PassingMarks = passingMarks;
        Weightage = weightage;
        DisplayOrder = displayOrder;
        ExamDate = examDate;
        StartTime = string.IsNullOrWhiteSpace(startTime) ? null : startTime.Trim();
        EndTime = string.IsNullOrWhiteSpace(endTime) ? null : endTime.Trim();
        RoomNumber = string.IsNullOrWhiteSpace(roomNumber) ? null : roomNumber.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
