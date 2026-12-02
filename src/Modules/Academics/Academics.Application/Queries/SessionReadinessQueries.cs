using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts;
using School.Academics.Domain.Enums;
using School.Attendance.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Queries;

public record GetSessionReadinessQuery(Guid AcademicYearId) : IQuery<SessionReadinessDto>;

public class GetSessionReadinessQueryHandler : IQueryHandler<GetSessionReadinessQuery, SessionReadinessDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetSessionReadinessQueryHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<SessionReadinessDto>> HandleAsync(
        GetSessionReadinessQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<SessionReadinessDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var examIds = await _db.Exams
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.AcademicYearId == query.AcademicYearId)
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);

        var examSubjectIds = await _db.ExamSubjects
            .AsNoTracking()
            .Where(es => es.TenantId == tenantId && examIds.Contains(es.ExamId))
            .Select(es => es.Id)
            .ToListAsync(cancellationToken);

        var unapprovedSheets = await _db.MarkSheets
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId &&
                        examSubjectIds.Contains(m.ExamSubjectId) &&
                        m.Status != MarkSheetStatus.Approved &&
                        m.Status != MarkSheetStatus.Published)
            .ToListAsync(cancellationToken);

        var publishedCards = await _db.ReportCards
            .AsNoTracking()
            .CountAsync(r => r.TenantId == tenantId && r.AcademicYearId == query.AcademicYearId, cancellationToken);

        var totalResults = await _db.MarkEntries
            .AsNoTracking()
            .Where(me => me.TenantId == tenantId && me.MarkSheet != null && examSubjectIds.Contains(me.MarkSheet.ExamSubjectId))
            .Select(me => me.StudentId)
            .Distinct()
            .CountAsync(cancellationToken);

        var blockers = new List<SessionReadinessBlockerDto>();
        if (unapprovedSheets.Count > 0)
        {
            blockers.Add(new SessionReadinessBlockerDto(
                "MarkSheets",
                $"{unapprovedSheets.Count} mark sheet(s) are still Draft or Submitted (not yet Approved/Published).",
                unapprovedSheets.Count));
        }

        if (examIds.Count > 0 && publishedCards == 0)
        {
            blockers.Add(new SessionReadinessBlockerDto(
                "ReportCards",
                "No report cards have been generated for this academic year yet.",
                1));
        }

        return Result<SessionReadinessDto>.Success(new SessionReadinessDto(
            query.AcademicYearId,
            blockers.Count == 0,
            unapprovedSheets.Count,
            totalResults,
            publishedCards,
            blockers));
    }
}

public record GetClassAnnualSummaryQuery(Guid AcademicYearId, Guid SectionId) : IQuery<List<SectionAnnualStudentSummaryDto>>;

public class GetClassAnnualSummaryQueryHandler : IQueryHandler<GetClassAnnualSummaryQuery, List<SectionAnnualStudentSummaryDto>>
{
    private readonly ITenantContext _tenantContext;
    private readonly ISessionAcademicsService _sessionAcademicsService;

    public GetClassAnnualSummaryQueryHandler(
        ITenantContext tenantContext,
        ISessionAcademicsService sessionAcademicsService)
    {
        _tenantContext = tenantContext;
        _sessionAcademicsService = sessionAcademicsService;
    }

    public async Task<Result<List<SectionAnnualStudentSummaryDto>>> HandleAsync(
        GetClassAnnualSummaryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<List<SectionAnnualStudentSummaryDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var list = await _sessionAcademicsService.GetSectionAnnualSummariesAsync(
            _tenantContext.TenantId.Value,
            query.AcademicYearId,
            query.SectionId,
            cancellationToken);

        return Result<List<SectionAnnualStudentSummaryDto>>.Success(list);
    }
}
