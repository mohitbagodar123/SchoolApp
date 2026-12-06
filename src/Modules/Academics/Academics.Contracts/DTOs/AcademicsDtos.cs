namespace School.Academics.Contracts.DTOs;

public record GradeBandDto(
    decimal MinPercentage,
    decimal MaxPercentage,
    string GradeLabel,
    decimal GradePoint,
    string? Description);

public record GradeScaleDto(
    Guid Id,
    string Name,
    string Type,
    bool IsDefault,
    List<GradeBandDto> Bands);

public record ExamSubjectDto(
    Guid Id,
    Guid ExamId,
    Guid SubjectId,
    string SubjectName,
    string SubjectCode,
    Guid ClassRoomId,
    decimal MaxMarks,
    decimal PassingMarks,
    decimal Weightage,
    int DisplayOrder,
    DateOnly? ExamDate = null,
    string? StartTime = null,
    string? EndTime = null,
    string? RoomNumber = null);

public record ExamDto(
    Guid Id,
    Guid AcademicYearId,
    Guid? TermId,
    string Name,
    string Code,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    List<ExamSubjectDto> Subjects);

public record MarkEntryDto(
    Guid Id,
    Guid MarkSheetId,
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    decimal? MarksObtained,
    bool IsAbsent,
    bool IsExempt,
    string? Remarks,
    int Version,
    string? GradeLabel,
    decimal? GradePoint);

public record MarkSheetDto(
    Guid Id,
    Guid ExamSubjectId,
    Guid SectionId,
    string Status,
    int Version,
    Guid? SubmittedByUserId,
    DateTimeOffset? SubmittedAt,
    Guid? ApprovedByUserId,
    DateTimeOffset? ApprovedAt,
    Guid? PublishedByUserId,
    DateTimeOffset? PublishedAt,
    Guid? ReopenedByUserId,
    DateTimeOffset? ReopenedAt,
    string? ReopenReason,
    decimal MaxMarks,
    decimal PassingMarks,
    List<MarkEntryDto> Entries);

public record MarksBulkUpdateItemDto(
    Guid StudentId,
    decimal? MarksObtained,
    bool IsAbsent,
    bool IsExempt,
    string? Remarks,
    int BaseVersion);

public record MarksConflictItemDto(
    Guid StudentId,
    int CurrentVersion,
    decimal? CurrentMarks,
    bool IsAbsent,
    bool IsExempt);

public record MarksBulkUpdateResultDto(
    bool HasConflicts,
    List<MarkEntryDto> UpdatedEntries,
    List<MarksConflictItemDto> Conflicts);

public record StudentSubjectResultDto(
    Guid ExamId,
    string ExamName,
    Guid SubjectId,
    string SubjectName,
    decimal MaxMarks,
    decimal? MarksObtained,
    bool IsAbsent,
    bool IsExempt,
    string GradeLabel,
    decimal Percentage);

public record ReportCardSubjectScoreDto(
    string SubjectName,
    string SubjectCode,
    decimal MaxMarks,
    decimal PassingMarks,
    decimal? MarksObtained,
    bool IsAbsent,
    bool IsExempt,
    string GradeLabel,
    decimal? GradePoint,
    string? Remarks,
    bool IsProvisional = false,
    bool IsPending = false);

public record ReportCardSummaryDto(
    Guid Id,
    Guid StudentId,
    Guid AcademicYearId,
    Guid? ExamId,
    string ExamName,
    int Version,
    decimal TotalMarksObtained,
    decimal MaxPossibleMarks,
    decimal Percentage,
    string OverallGrade,
    int? Rank,
    string Status,
    DateTimeOffset? PublishedAt,
    DateTimeOffset? FirstReadAt);

public record ReportCardDetailDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string RollNumber,
    string ClassName,
    string SectionName,
    string SchoolName,
    string? SchoolBoard,
    string AcademicYearName,
    string ExamName,
    int Version,
    List<ReportCardSubjectScoreDto> Subjects,
    decimal TotalMarksObtained,
    decimal MaxPossibleMarks,
    decimal Percentage,
    string OverallGrade,
    int? Rank,
    int AttendanceDaysTotal,
    int AttendanceDaysPresent,
    decimal AttendancePercentage,
    string? TeacherRemarks,
    string? PrincipalRemarks,
    DateTimeOffset? PublishedAt,
    DateTimeOffset? FirstReadAt,
    bool IsProvisional = false);

public record PendingMarkSheetsDto(
    int DraftCount,
    int SubmittedCount,
    int ApprovedCount);

public record HomeworkCompletionDto(
    Guid StudentId,
    bool IsCompleted,
    DateTimeOffset MarkedAt);

public record HomeworkAssignmentDto(
    Guid Id,
    Guid SectionId,
    Guid SubjectId,
    string SubjectName,
    string Title,
    string Instructions,
    DateOnly AssignedDate,
    DateOnly DueDate,
    string? AttachmentUrl,
    Guid PublishedByUserId,
    DateTimeOffset CreatedAt,
    List<HomeworkCompletionDto> Completions);

public record HomeworkCompletionItemDto(
    Guid StudentId,
    bool IsCompleted);
