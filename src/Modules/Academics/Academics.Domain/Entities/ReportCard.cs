using School.Academics.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Academics.Domain.Entities;

public class ReportCard : TenantEntity
{
    protected ReportCard() { }

    public Guid StudentId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid? TermId { get; private set; }
    public Guid? ExamId { get; private set; }
    public int Version { get; private set; } = 1;

    public decimal TotalMarksObtained { get; private set; }
    public decimal MaxPossibleMarks { get; private set; }
    public decimal Percentage { get; private set; }
    public string OverallGrade { get; private set; } = string.Empty;
    public int? Rank { get; private set; }

    public int AttendanceDaysTotal { get; private set; }
    public int AttendanceDaysPresent { get; private set; }
    public decimal AttendancePercentage { get; private set; }

    public string? TeacherRemarks { get; private set; }
    public string PdfBlobKey { get; private set; } = string.Empty;
    public ReportCardStatus Status { get; private set; } = ReportCardStatus.Generated;

    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? FirstReadAt { get; private set; }
    public Guid? FirstReadByUserId { get; private set; }

    public static ReportCard Create(
        Guid tenantId,
        Guid studentId,
        Guid academicYearId,
        Guid? termId,
        Guid? examId,
        int version,
        decimal totalMarksObtained,
        decimal maxPossibleMarks,
        decimal percentage,
        string overallGrade,
        int? rank,
        int attendanceDaysTotal,
        int attendanceDaysPresent,
        decimal attendancePercentage,
        string? teacherRemarks,
        string pdfBlobKey)
    {
        return new ReportCard
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StudentId = studentId,
            AcademicYearId = academicYearId,
            TermId = termId,
            ExamId = examId,
            Version = version,
            TotalMarksObtained = totalMarksObtained,
            MaxPossibleMarks = maxPossibleMarks,
            Percentage = percentage,
            OverallGrade = overallGrade,
            Rank = rank,
            AttendanceDaysTotal = attendanceDaysTotal,
            AttendanceDaysPresent = attendanceDaysPresent,
            AttendancePercentage = attendancePercentage,
            TeacherRemarks = teacherRemarks?.Trim(),
            PdfBlobKey = pdfBlobKey,
            Status = ReportCardStatus.Generated,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Publish(DateTimeOffset at)
    {
        Status = ReportCardStatus.Published;
        PublishedAt = at;
        UpdatedAt = at;
    }

    public void MarkAsRead(Guid userId, DateTimeOffset at)
    {
        if (FirstReadAt == null)
        {
            FirstReadAt = at;
            FirstReadByUserId = userId;
            UpdatedAt = at;
        }
    }
}
