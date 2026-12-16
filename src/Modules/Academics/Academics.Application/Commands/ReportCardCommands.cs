using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.Academics.Contracts.Events;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Attendance.Contracts;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Academics.Application.Commands;

public record GenerateReportCardsCommand(
    Guid ExamId,
    Guid SectionId,
    string Language = "en") : ICommand<List<ReportCardSummaryDto>>;

public class GenerateReportCardsCommandHandler : ICommandHandler<GenerateReportCardsCommand, List<ReportCardSummaryDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ITenantService _tenantService;
    private readonly IAttendanceService _attendanceService;
    private readonly IReportCardPdfGenerator _pdfGenerator;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<GenerateReportCardsCommandHandler> _logger;
    private readonly ISchoolSignatureService? _signatureService;
    private readonly IStaffSignatureService? _staffSignatureService;
    private readonly ISubjectDirectory? _subjectDirectory;

    public GenerateReportCardsCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        IStudentDirectory studentDirectory,
        ITenantService tenantService,
        IAttendanceService attendanceService,
        IReportCardPdfGenerator pdfGenerator,
        IOutboxWriter outboxWriter,
        ILogger<GenerateReportCardsCommandHandler> logger,
        ISchoolSignatureService? signatureService = null,
        IStaffSignatureService? staffSignatureService = null,
        ISubjectDirectory? subjectDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _studentDirectory = studentDirectory;
        _tenantService = tenantService;
        _attendanceService = attendanceService;
        _pdfGenerator = pdfGenerator;
        _outboxWriter = outboxWriter;
        _logger = logger;
        _signatureService = signatureService;
        _staffSignatureService = staffSignatureService;
        _subjectDirectory = subjectDirectory;
    }

    public async Task<Result<List<ReportCardSummaryDto>>> HandleAsync(GenerateReportCardsCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<ReportCardSummaryDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var exam = await _db.Exams
            .Include(e => e.Subjects)
            .FirstOrDefaultAsync(e => e.Id == command.ExamId && e.TenantId == tenantId.Value, cancellationToken);

        if (exam == null)
        {
            return Result<List<ReportCardSummaryDto>>.Failure(Error.NotFound("EXAM_NOT_FOUND", "Exam not found."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId.Value, cancellationToken);
        var students = await _studentDirectory.GetStudentsBySectionAsync(tenantId.Value, command.SectionId, cancellationToken);

        var examSubjects = exam.Subjects.ToList();
        var subjectIds = examSubjects.Select(s => s.Id).ToList();

        // Load all mark sheets for this exam and section
        var markSheets = await _db.MarkSheets
            .Include(ms => ms.Entries)
            .Where(ms => ms.TenantId == tenantId.Value &&
                         ms.SectionId == command.SectionId &&
                         subjectIds.Contains(ms.ExamSubjectId))
            .ToListAsync(cancellationToken);

        if (markSheets.Count == 0 || markSheets.Any(ms => ms.Status is not (MarkSheetStatus.Approved or MarkSheetStatus.Published)))
        {
            return Result<List<ReportCardSummaryDto>>.Failure(
                Error.Conflict("MARK_SHEETS_NOT_APPROVED", "All mark sheets for the section must be Approved or Published before generating report cards."));
        }

        var gradeScale = await _db.GradeScales
            .FirstOrDefaultAsync(g => g.TenantId == tenantId.Value && g.IsDefault, cancellationToken)
            ?? GradeScale.Create(tenantId.Value, "CBSE", GradeScaleType.Letter, true);

        var targetClassRoomId = students.FirstOrDefault()?.ClassRoomId;
        var electiveFlagBySubject = new Dictionary<Guid, bool>();
        if (_subjectDirectory is not null && targetClassRoomId.HasValue)
        {
            var classSubjects = await _subjectDirectory.GetSubjectsForClassAsync(
                tenantId.Value, targetClassRoomId.Value, cancellationToken);
            electiveFlagBySubject = classSubjects.ToDictionary(s => s.Id, s => s.IsElective);
        }

        var electivesByStudent = await _studentDirectory.GetStudentElectiveSubjectIdsAsync(
            tenantId.Value,
            students.Select(s => s.Id).ToList(),
            exam.AcademicYearId,
            cancellationToken);

        // Precompute raw totals to calculate class ranks deterministically per ACA-006
        var studentScores = new List<(StudentSummaryDto Student, decimal TotalObtained, decimal TotalMax, decimal Pct, List<ReportCardSubjectScoreDto> Scores)>();

        foreach (var student in students)
        {
            decimal totalObtained = 0m;
            decimal totalMax = 0m;
            var subjectScores = new List<ReportCardSubjectScoreDto>();
            electivesByStudent.TryGetValue(student.Id, out var studentElectives);

            foreach (var es in examSubjects)
            {
                if (electiveFlagBySubject.TryGetValue(es.SubjectId, out var isElective) &&
                    isElective &&
                    (studentElectives is null || !studentElectives.Contains(es.SubjectId)))
                {
                    continue;
                }

                var sheet = markSheets.FirstOrDefault(ms => ms.ExamSubjectId == es.Id);
                var entry = sheet?.Entries.FirstOrDefault(e => e.StudentId == student.Id);

                decimal? marks = entry?.MarksObtained;
                bool isAbsent = entry?.IsAbsent ?? false;
                bool isExempt = entry?.IsExempt ?? false;

                if (!isExempt)
                {
                    totalMax += es.MaxMarks;
                    totalObtained += marks ?? 0m;
                }

                decimal subjectPct = marks.HasValue && es.MaxMarks > 0 ? (marks.Value / es.MaxMarks) * 100m : 0m;
                var (gradeLabel, gradePoint) = gradeScale.GetGrade(subjectPct);

                subjectScores.Add(new ReportCardSubjectScoreDto(
                    $"Subject-{es.SubjectId.ToString()[..6]}",
                    "SUB",
                    es.MaxMarks,
                    es.PassingMarks,
                    marks,
                    isAbsent,
                    isExempt,
                    gradeLabel,
                    gradePoint,
                    entry?.Remarks));
            }

            decimal overallPct = totalMax > 0 ? Math.Round((totalObtained / totalMax) * 100m, 2) : 0m;
            studentScores.Add((student, totalObtained, totalMax, overallPct, subjectScores));
        }

        // Rank calculation per ACA-006 (highest percentage gets rank 1)
        var rankedStudents = studentScores.OrderByDescending(s => s.Pct).ToList();
        var generatedCards = new List<ReportCardSummaryDto>();
        var now = DateTimeOffset.UtcNow;

        for (int i = 0; i < rankedStudents.Count; i++)
        {
            var item = rankedStudents[i];
            int rank = i + 1;
            var (overallGrade, _) = gradeScale.GetGrade(item.Pct);

            // Fetch attendance summary per ACA-007
            var attSummary = await _attendanceService.GetStudentAttendanceSummaryAsync(tenantId.Value, item.Student.Id, cancellationToken);
            int attTotal = attSummary?.TotalSessions ?? 0;
            int attPresent = (attSummary?.PresentCount ?? 0) + (attSummary?.LateCount ?? 0);
            decimal attPct = attSummary != null ? (decimal)attSummary.AttendancePercentage : 100m;

            var detailModel = new ReportCardDetailDto(
                Guid.CreateVersion7(),
                item.Student.Id,
                item.Student.FullName,
                item.Student.AdmissionNumber,
                item.Student.RollNumber ?? "N/A",
                "Class",
                "Section",
                school?.Name ?? "Vidyalaya School",
                school?.Board ?? "CBSE",
                "2026-2027",
                exam.Name,
                1,
                item.Scores,
                item.TotalObtained,
                item.TotalMax,
                item.Pct,
                overallGrade,
                rank,
                attTotal,
                attPresent,
                attPct,
                "Satisfactory progress.",
                "Promoted to next grade on merit.",
                now,
                null);

            // Render PDF via QuestPDF per ACA-007
            var schoolSigs = _signatureService is not null
                ? await _signatureService.GetSignatureBytesAsync(tenantId.Value, cancellationToken)
                : null;
            var teacherSig = _staffSignatureService is not null
                ? await _staffSignatureService.GetClassTeacherSignatureAsync(tenantId.Value, command.SectionId, cancellationToken)
                : null;
            var pdfSigs = (schoolSigs is null && teacherSig is null)
                ? null
                : new PdfSignatureAssets(
                    ClassTeacherSignature: teacherSig?.SignatureBytes,
                    ClassTeacherName: teacherSig?.FullName,
                    PrincipalSignature: schoolSigs?.PrincipalSignature,
                    PrincipalName: schoolSigs?.PrincipalName,
                    SchoolSeal: schoolSigs?.SchoolSeal);

            var pdfBytes = _pdfGenerator.GeneratePdf(detailModel, command.Language, pdfSigs);
            var blobKey = $"report-cards/{tenantId.Value}/{exam.Id}/{item.Student.Id}_v1.pdf";

            var reportCard = ReportCard.Create(
                tenantId.Value,
                item.Student.Id,
                exam.AcademicYearId,
                exam.TermId,
                exam.Id,
                1,
                item.TotalObtained,
                item.TotalMax,
                item.Pct,
                overallGrade,
                rank,
                attTotal,
                attPresent,
                attPct,
                detailModel.TeacherRemarks,
                blobKey);

            reportCard.Publish(now);
            await _db.ReportCards.AddAsync(reportCard, cancellationToken);

            var eventPayload = new ReportCardGeneratedEvent(tenantId.Value, reportCard.Id, item.Student.Id, blobKey, now);
            await _outboxWriter.EnqueueAsync(eventPayload, tenantId.Value, "messaging", cancellationToken);

            generatedCards.Add(new ReportCardSummaryDto(
                reportCard.Id,
                reportCard.StudentId,
                reportCard.AcademicYearId,
                reportCard.ExamId,
                exam.Name,
                reportCard.Version,
                reportCard.TotalMarksObtained,
                reportCard.MaxPossibleMarks,
                reportCard.Percentage,
                reportCard.OverallGrade,
                reportCard.Rank,
                reportCard.Status.ToString(),
                reportCard.PublishedAt,
                reportCard.FirstReadAt));
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Result<List<ReportCardSummaryDto>>.Success(generatedCards);
    }
}

public record MarkReportCardReadCommand(Guid ReportCardId) : ICommand<bool>;

public class MarkReportCardReadCommandHandler : ICommandHandler<MarkReportCardReadCommand, bool>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public MarkReportCardReadCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<bool>> HandleAsync(MarkReportCardReadCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var card = await _db.ReportCards.FirstOrDefaultAsync(
            c => c.Id == command.ReportCardId && c.TenantId == tenantId.Value,
            cancellationToken);

        if (card == null)
        {
            return Result<bool>.Failure(Error.NotFound("REPORT_CARD_NOT_FOUND", "Report card not found."));
        }

        if (_currentUser.IsAuthenticated &&
            (string.Equals(_currentUser.Role, "Parent", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(_currentUser.Role, "Student", StringComparison.OrdinalIgnoreCase)) &&
            _userDirectory is not null &&
            _guardianLinks is not null)
        {
            var mobile = _currentUser.UserId.HasValue
                ? await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken)
                : null;
            var linked = !string.IsNullOrWhiteSpace(mobile)
                ? await _guardianLinks.GetLinkedStudentsForGuardianMobileAsync(tenantId.Value, mobile, cancellationToken)
                : [];
            if (!linked.Any(s => s.StudentId == card.StudentId))
            {
                return Result<bool>.Failure(Error.Forbidden("ACCESS_DENIED", "You can only mark your own linked children's report cards as read."));
            }
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        var now = DateTimeOffset.UtcNow;

        card.MarkAsRead(userId, now);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
