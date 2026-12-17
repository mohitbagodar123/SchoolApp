using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts;
using School.Academics.Domain.Enums;
using School.Attendance.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Academics.Application.Queries;

public record GetSessionReadinessQuery(Guid AcademicYearId) : IQuery<SessionReadinessDto>;

public class GetSessionReadinessQueryHandler : IQueryHandler<GetSessionReadinessQuery, SessionReadinessDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ISubjectDirectory? _subjectDirectory;
    private readonly ISchoolStructureDirectory? _schoolStructureDirectory;

    public GetSessionReadinessQueryHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ISubjectDirectory? subjectDirectory = null,
        ISchoolStructureDirectory? schoolStructureDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _subjectDirectory = subjectDirectory;
        _schoolStructureDirectory = schoolStructureDirectory;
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
        var exams = await _db.Exams
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.AcademicYearId == query.AcademicYearId)
            .Select(e => new { e.Id, e.Name })
            .ToListAsync(cancellationToken);
        var examIds = exams.Select(e => e.Id).ToList();
        var examNameById = exams.ToDictionary(e => e.Id, e => e.Name);

        var examSubjects = await _db.ExamSubjects
            .AsNoTracking()
            .Where(es => es.TenantId == tenantId && examIds.Contains(es.ExamId))
            .Select(es => new { es.Id, es.ExamId, es.SubjectId, es.ClassRoomId })
            .ToListAsync(cancellationToken);
        var examSubjectIds = examSubjects.Select(es => es.Id).ToList();
        var examSubjectById = examSubjects.ToDictionary(es => es.Id);

        var unapprovedSheets = await _db.MarkSheets
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId &&
                        examSubjectIds.Contains(m.ExamSubjectId) &&
                        m.Status != MarkSheetStatus.Approved &&
                        m.Status != MarkSheetStatus.Published &&
                        m.Entries.Any())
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
            var subjectMap = _subjectDirectory is not null
                ? (await _subjectDirectory.GetSubjectsAsync(tenantId, cancellationToken)).ToDictionary(s => s.Id)
                : [];

            var details = new List<string>();
            foreach (var sheet in unapprovedSheets.Take(20))
            {
                examSubjectById.TryGetValue(sheet.ExamSubjectId, out var es);
                var examName = es is not null && examNameById.TryGetValue(es.ExamId, out var en) ? en : "Exam";
                var subLabel = es is not null && subjectMap.TryGetValue(es.SubjectId, out var sub)
                    ? $"{sub.Name} ({sub.Code})"
                    : "Subject";

                var classSectionLabel = "Section";
                if (es is not null && _schoolStructureDirectory is not null)
                {
                    var labels = await _schoolStructureDirectory.GetLabelsAsync(
                        tenantId, es.ClassRoomId, sheet.SectionId, query.AcademicYearId, cancellationToken);
                    if (labels is not null)
                    {
                        classSectionLabel = $"{labels.ClassName} - {labels.SectionName}";
                    }
                }

                var nextAction = sheet.Status == MarkSheetStatus.Submitted
                    ? "Approve & publish in Marks Approval"
                    : "Submit marks in Marks Entry, then approve in Marks Approval";

                details.Add($"{examName} • {classSectionLabel} • {subLabel} — Status: {sheet.Status} ({nextAction})");
            }

            if (unapprovedSheets.Count > 20)
            {
                details.Add($"...and {unapprovedSheets.Count - 20} more unapproved mark sheet(s).");
            }

            blockers.Add(new SessionReadinessBlockerDto(
                "MarkSheets",
                $"{unapprovedSheets.Count} mark sheet(s) are still Draft or Submitted (not yet Approved/Published).",
                unapprovedSheets.Count,
                unapprovedSheets.First().SectionId,
                details));
        }

        if (examIds.Count > 0 && publishedCards == 0)
        {
            blockers.Add(new SessionReadinessBlockerDto(
                "ReportCards",
                "No report cards have been generated for this academic year yet.",
                1,
                null,
                ["Open Marks Approval or Report Cards Hub to generate and publish report cards for this academic year."]));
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
