using School.Academics.Contracts.DTOs;

namespace School.Academics.Contracts;

public interface IAcademicsService
{
    Task<List<ReportCardSummaryDto>> GetStudentReportCardsAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default);

    Task<List<StudentSubjectResultDto>> GetStudentResultsTrendAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default);

    Task<ReportCardDetailDto?> GetReportCardDetailAsync(Guid tenantId, Guid reportCardId, CancellationToken cancellationToken = default);

    Task<PendingMarkSheetsDto> GetPendingMarkSheetsSummaryAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
