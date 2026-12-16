namespace School.Academics.Contracts;

public record SessionReadinessBlockerDto(
    string Category,
    string Message,
    int Count,
    Guid? SectionId = null,
    List<string>? Details = null);

public record SessionReadinessDto(
    Guid AcademicYearId,
    bool IsReady,
    int UnapprovedMarkSheetsCount,
    int TotalStudentsWithResults,
    int TotalReportCardsPublished,
    List<SessionReadinessBlockerDto> Blockers);

public record SectionAnnualStudentSummaryDto(
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    decimal TotalMarksObtained,
    decimal MaxPossibleMarks,
    decimal AnnualPercentage,
    decimal AttendancePercentage,
    string SuggestedOutcome,
    int Rank);

public record BulkReportCardResultDto(
    int SectionsProcessed,
    int ReportCardsGenerated);

public record CloneTimetableResultDto(
    int SlotsCopied,
    int SlotsSkipped);

public interface ISessionAcademicsService
{
    Task<List<SectionAnnualStudentSummaryDto>> GetSectionAnnualSummariesAsync(
        Guid tenantId,
        Guid academicYearId,
        Guid sectionId,
        CancellationToken cancellationToken = default);
}
