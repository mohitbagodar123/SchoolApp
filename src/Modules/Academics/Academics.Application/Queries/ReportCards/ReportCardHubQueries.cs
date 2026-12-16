using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Application.Queries.AdmitCards;
using School.Academics.Contracts.DTOs;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Attendance.Contracts;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Academics.Application.Queries.ReportCards;

public record GetSectionReportCardsDataQuery(
    Guid ExamId,
    Guid SectionId,
    Guid? StudentId = null) : IQuery<List<ReportCardDetailDto>>;

public class GetSectionReportCardsDataQueryHandler
    : IQueryHandler<GetSectionReportCardsDataQuery, List<ReportCardDetailDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ISubjectDirectory _subjectDirectory;
    private readonly ITenantService _tenantService;
    private readonly ISchoolStructureDirectory _schoolStructureDirectory;
    private readonly IAttendanceService _attendanceService;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetSectionReportCardsDataQueryHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        IStudentDirectory studentDirectory,
        ISubjectDirectory subjectDirectory,
        ITenantService tenantService,
        ISchoolStructureDirectory schoolStructureDirectory,
        IAttendanceService attendanceService,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _studentDirectory = studentDirectory;
        _subjectDirectory = subjectDirectory;
        _tenantService = tenantService;
        _schoolStructureDirectory = schoolStructureDirectory;
        _attendanceService = attendanceService;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<List<ReportCardDetailDto>>> HandleAsync(
        GetSectionReportCardsDataQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<ReportCardDetailDto>>.Failure(
                Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var exam = await _db.Exams
            .AsNoTracking()
            .Include(e => e.Subjects)
            .FirstOrDefaultAsync(e => e.TenantId == tenantId.Value && e.Id == query.ExamId, cancellationToken)
            .ConfigureAwait(false);

        if (exam is null)
        {
            return Result<List<ReportCardDetailDto>>.Failure(
                Error.NotFound("EXAM_NOT_FOUND", "Examination record not found."));
        }

        var allowedStudentIds = await ParentAdmitScopeHelper.ResolveAllowedStudentIdsAsync(
            tenantId.Value, _currentUser, _userDirectory, _guardianLinks, cancellationToken)
            .ConfigureAwait(false);

        bool isRestrictedCaller = allowedStudentIds is not null;

        var allStudents = await _studentDirectory
            .GetStudentsBySectionAsync(tenantId.Value, query.SectionId, cancellationToken)
            .ConfigureAwait(false);

        if (allStudents.Count == 0)
        {
            return Result<List<ReportCardDetailDto>>.Success([]);
        }

        var targetClassRoomId = allStudents.First().ClassRoomId;
        var classSubjects = exam.Subjects
            .Where(s => s.ClassRoomId == targetClassRoomId)
            .ToList();
        var examSubjects = (classSubjects.Count > 0 ? classSubjects : exam.Subjects.ToList())
            .OrderBy(s => s.DisplayOrder)
            .ToList();

        var examSubjectIds = examSubjects.Select(s => s.Id).ToList();

        var markSheetsQuery = _db.MarkSheets
            .AsNoTracking()
            .Include(ms => ms.Entries)
            .Where(ms => ms.TenantId == tenantId.Value &&
                         ms.SectionId == query.SectionId &&
                         examSubjectIds.Contains(ms.ExamSubjectId));

        if (isRestrictedCaller)
        {
            markSheetsQuery = markSheetsQuery.Where(
                ms => ms.Status == MarkSheetStatus.Approved || ms.Status == MarkSheetStatus.Published);
        }

        var markSheets = await markSheetsQuery.ToListAsync(cancellationToken).ConfigureAwait(false);

        // Parents/Students only see report cards once at least one marksheet is Approved/Published
        if (isRestrictedCaller && markSheets.Count == 0)
        {
            return Result<List<ReportCardDetailDto>>.Success([]);
        }

        var sheetByExamSubject = markSheets.ToDictionary(ms => ms.ExamSubjectId, ms => ms);

        var subjectsCatalog = await _subjectDirectory
            .GetSubjectsAsync(tenantId.Value, cancellationToken)
            .ConfigureAwait(false);
        var subjectMap = subjectsCatalog.ToDictionary(s => s.Id, s => s);

        var classSubjectsCatalog = await _subjectDirectory
            .GetSubjectsForClassAsync(tenantId.Value, targetClassRoomId, cancellationToken)
            .ConfigureAwait(false);
        var electiveFlagBySubject = classSubjectsCatalog.ToDictionary(s => s.Id, s => s.IsElective);

        var electivesByStudent = await _studentDirectory
            .GetStudentElectiveSubjectIdsAsync(
                tenantId.Value,
                allStudents.Select(s => s.Id).ToList(),
                exam.AcademicYearId,
                cancellationToken)
            .ConfigureAwait(false);

        var gradeScale = await _db.GradeScales
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.TenantId == tenantId.Value && g.IsDefault, cancellationToken)
            .ConfigureAwait(false)
            ?? GradeScale.Create(tenantId.Value, "CBSE", GradeScaleType.Letter, true);

        var school = await _tenantService.GetSchoolByIdAsync(tenantId.Value, cancellationToken).ConfigureAwait(false);
        var structure = await _schoolStructureDirectory.GetLabelsAsync(
            tenantId.Value,
            targetClassRoomId,
            query.SectionId,
            exam.AcademicYearId,
            cancellationToken).ConfigureAwait(false);

        // Compute scores across all students in the section first so rank is accurate
        var computed = new List<(
            StudentSummaryDto Student,
            decimal TotalObtained,
            decimal TotalMax,
            decimal Pct,
            List<ReportCardSubjectScoreDto> Scores,
            bool IsProvisional)>();

        foreach (var student in allStudents)
        {
            decimal totalObtained = 0m;
            decimal totalMax = 0m;
            bool cardProvisional = false;
            var scores = new List<ReportCardSubjectScoreDto>();
            electivesByStudent.TryGetValue(student.Id, out var studentElectives);

            foreach (var es in examSubjects)
            {
                subjectMap.TryGetValue(es.SubjectId, out var subInfo);
                var isElective = electiveFlagBySubject.TryGetValue(es.SubjectId, out var eFlag)
                    ? eFlag
                    : (subInfo?.IsElective ?? false);

                if (isElective && (studentElectives is null || !studentElectives.Contains(es.SubjectId)))
                {
                    continue;
                }

                var subName = subInfo?.Name ?? $"Subject-{es.SubjectId.ToString()[..6]}";
                var subCode = subInfo?.Code ?? "SUB";

                sheetByExamSubject.TryGetValue(es.Id, out var sheet);
                var entry = sheet?.Entries.FirstOrDefault(e => e.StudentId == student.Id);

                if (sheet is null || entry is null)
                {
                    cardProvisional = true;
                    scores.Add(new ReportCardSubjectScoreDto(
                        subName,
                        subCode,
                        es.MaxMarks,
                        es.PassingMarks,
                        null,
                        false,
                        false,
                        "-",
                        null,
                        null,
                        IsProvisional: false,
                        IsPending: true));
                    continue;
                }

                bool subjectProvisional = sheet.Status is not (MarkSheetStatus.Approved or MarkSheetStatus.Published);
                if (subjectProvisional)
                {
                    cardProvisional = true;
                }

                decimal? marks = entry.MarksObtained;
                if (!entry.IsExempt)
                {
                    totalMax += es.MaxMarks;
                    totalObtained += marks ?? 0m;
                }

                decimal subjectPct = marks.HasValue && es.MaxMarks > 0
                    ? (marks.Value / es.MaxMarks) * 100m
                    : 0m;
                var (gradeLabel, gradePoint) = entry.IsAbsent
                    ? ("AB", (decimal?)0m)
                    : entry.IsExempt
                        ? ("EX", null)
                        : gradeScale.GetGrade(subjectPct);

                scores.Add(new ReportCardSubjectScoreDto(
                    subName,
                    subCode,
                    es.MaxMarks,
                    es.PassingMarks,
                    marks,
                    entry.IsAbsent,
                    entry.IsExempt,
                    gradeLabel,
                    gradePoint,
                    entry.Remarks,
                    IsProvisional: subjectProvisional,
                    IsPending: false));
            }

            decimal overallPct = totalMax > 0 ? Math.Round((totalObtained / totalMax) * 100m, 2) : 0m;
            computed.Add((student, totalObtained, totalMax, overallPct, scores, cardProvisional));
        }

        // Standard competition ranking (1, 1, 3) by overall percentage
        var orderedByPct = computed.OrderByDescending(c => c.Pct).ToList();
        var rankByStudentId = new Dictionary<Guid, int>();
        int currentRank = 0;
        decimal? previousPct = null;
        for (int i = 0; i < orderedByPct.Count; i++)
        {
            var item = orderedByPct[i];
            if (previousPct != item.Pct)
            {
                currentRank = i + 1;
                previousPct = item.Pct;
            }
            rankByStudentId[item.Student.Id] = currentRank;
        }

        // Filter to allowed students and optional studentId
        var filtered = computed.AsEnumerable();
        if (allowedStudentIds is not null)
        {
            filtered = filtered.Where(c => allowedStudentIds.Contains(c.Student.Id));
        }
        if (query.StudentId.HasValue)
        {
            filtered = filtered.Where(c => c.Student.Id == query.StudentId.Value);
        }

        var existingPublishedCards = await _db.ReportCards
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId.Value && r.ExamId == exam.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var publishedByStudent = existingPublishedCards
            .GroupBy(r => r.StudentId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.Version).First());

        var result = new List<ReportCardDetailDto>();
        foreach (var item in filtered.OrderBy(c => c.Student.RollNumber ?? c.Student.FullName))
        {
            var (overallGrade, _) = item.TotalMax > 0 ? gradeScale.GetGrade(item.Pct) : ("-", (decimal?)null);
            var attSummary = await _attendanceService
                .GetStudentAttendanceSummaryAsync(tenantId.Value, item.Student.Id, cancellationToken)
                .ConfigureAwait(false);

            int attTotal = attSummary?.TotalSessions ?? 0;
            int attPresent = (attSummary?.PresentCount ?? 0) + (attSummary?.LateCount ?? 0);
            decimal attPct = attSummary is not null ? (decimal)attSummary.AttendancePercentage : 100m;

            publishedByStudent.TryGetValue(item.Student.Id, out var existingCard);
            int rank = rankByStudentId.TryGetValue(item.Student.Id, out var r) ? r : 0;

            result.Add(new ReportCardDetailDto(
                existingCard?.Id ?? item.Student.Id,
                item.Student.Id,
                item.Student.FullName,
                item.Student.AdmissionNumber,
                item.Student.RollNumber ?? "N/A",
                structure?.ClassName ?? "—",
                structure?.SectionName ?? "—",
                school?.Name ?? "Vidyalaya School",
                school?.Board ?? "CBSE",
                structure?.AcademicYearName ?? "—",
                exam.Name,
                existingCard?.Version ?? 1,
                item.Scores,
                item.TotalObtained,
                item.TotalMax,
                item.Pct,
                overallGrade,
                item.TotalMax > 0 ? rank : null,
                attTotal,
                attPresent,
                attPct,
                existingCard?.TeacherRemarks ?? (item.IsProvisional ? "Provisional result." : "Satisfactory progress."),
                item.IsProvisional ? null : "Congratulations on your performance.",
                existingCard?.PublishedAt,
                existingCard?.FirstReadAt,
                IsProvisional: item.IsProvisional));
        }

        return Result<List<ReportCardDetailDto>>.Success(result);
    }
}

public record DownloadSectionReportCardsPdfQuery(
    Guid ExamId,
    Guid SectionId,
    Guid? StudentId = null,
    string Language = "en") : IQuery<(byte[] FileBytes, string FileName)>;

public class DownloadSectionReportCardsPdfQueryHandler
    : IQueryHandler<DownloadSectionReportCardsPdfQuery, (byte[] FileBytes, string FileName)>
{
    private readonly IQueryDispatcher _queryDispatcher;
    private readonly IReportCardPdfGenerator _pdfGenerator;
    private readonly ITenantContext _tenantContext;
    private readonly ISchoolSignatureService? _signatureService;
    private readonly IStaffSignatureService? _staffSignatureService;

    public DownloadSectionReportCardsPdfQueryHandler(
        IQueryDispatcher queryDispatcher,
        IReportCardPdfGenerator pdfGenerator,
        ITenantContext tenantContext,
        ISchoolSignatureService? signatureService = null,
        IStaffSignatureService? staffSignatureService = null)
    {
        _queryDispatcher = queryDispatcher;
        _pdfGenerator = pdfGenerator;
        _tenantContext = tenantContext;
        _signatureService = signatureService;
        _staffSignatureService = staffSignatureService;
    }

    public async Task<Result<(byte[] FileBytes, string FileName)>> HandleAsync(
        DownloadSectionReportCardsPdfQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var dataResult = await _queryDispatcher.QueryAsync(
            new GetSectionReportCardsDataQuery(query.ExamId, query.SectionId, query.StudentId),
            cancellationToken).ConfigureAwait(false);

        if (!dataResult.IsSuccess)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(dataResult.Error);
        }

        if (dataResult.Value.Count == 0)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(
                Error.NotFound("REPORT_CARDS_NOT_FOUND", "No report cards available for this selection."));
        }

        PdfSignatureAssets? pdfSigs = null;
        if (_tenantContext.TenantId.HasValue)
        {
            var tid = _tenantContext.TenantId.Value;
            var schoolSigs = _signatureService is not null
                ? await _signatureService.GetSignatureBytesAsync(tid, cancellationToken)
                : null;
            var teacherSig = _staffSignatureService is not null
                ? await _staffSignatureService.GetClassTeacherSignatureAsync(tid, query.SectionId, cancellationToken)
                : null;
            if (schoolSigs is not null || teacherSig is not null)
            {
                pdfSigs = new PdfSignatureAssets(
                    ClassTeacherSignature: teacherSig?.SignatureBytes,
                    ClassTeacherName: teacherSig?.FullName,
                    PrincipalSignature: schoolSigs?.PrincipalSignature,
                    PrincipalName: schoolSigs?.PrincipalName,
                    SchoolSeal: schoolSigs?.SchoolSeal);
            }
        }

        var bytes = _pdfGenerator.GenerateBulkPdf(dataResult.Value, query.Language, pdfSigs);
        var fileName = query.StudentId.HasValue
            ? $"ReportCard_{dataResult.Value.First().AdmissionNumber}.pdf"
            : $"ReportCards_Section_{query.SectionId}.pdf";

        return Result<(byte[] FileBytes, string FileName)>.Success((bytes, fileName));
    }
}
