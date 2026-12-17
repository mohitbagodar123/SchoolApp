using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Attendance.Contracts;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Academics.Application.Queries;

public record GetExamsQuery(Guid? AcademicYearId = null) : IQuery<List<ExamDto>>;

public class GetExamsQueryHandler : IQueryHandler<GetExamsQuery, List<ExamDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ISubjectDirectory _subjectDirectory;

    public GetExamsQueryHandler(IAcademicsDbContext db, ITenantContext tenantContext, ISubjectDirectory subjectDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _subjectDirectory = subjectDirectory;
    }

    public async Task<Result<List<ExamDto>>> HandleAsync(GetExamsQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<ExamDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.Exams
            .Include(e => e.Subjects)
            .Where(e => e.TenantId == tenantId.Value);

        if (query.AcademicYearId.HasValue && query.AcademicYearId.Value != Guid.Empty)
        {
            dbQuery = dbQuery.Where(e => e.AcademicYearId == query.AcademicYearId.Value);
        }

        var exams = await dbQuery.OrderByDescending(e => e.StartDate).ToListAsync(cancellationToken);
        var subjects = await _subjectDirectory.GetSubjectsAsync(tenantId.Value, cancellationToken);
        var subjectMap = subjects.ToDictionary(s => s.Id);

        var list = exams.Select(e => new ExamDto(
            e.Id,
            e.AcademicYearId,
            e.TermId,
            e.Name,
            e.Code,
            e.StartDate,
            e.EndDate,
            e.Status.ToString(),
            e.Subjects.Select(s =>
            {
                var subjectName = subjectMap.TryGetValue(s.SubjectId, out var sub) ? sub.Name : $"Subject-{s.SubjectId.ToString()[..6]}";
                var subjectCode = sub?.Code ?? "SUB";
                return new ExamSubjectDto(
                    s.Id,
                    s.ExamId,
                    s.SubjectId,
                    subjectName,
                    subjectCode,
                    s.ClassRoomId,
                    s.MaxMarks,
                    s.PassingMarks,
                    s.Weightage,
                    s.DisplayOrder,
                    s.ExamDate,
                    s.StartTime,
                    s.EndTime,
                    s.RoomNumber);
            }).ToList())).ToList();

        return Result<List<ExamDto>>.Success(list);
    }
}

public record GetOrCreateMarkSheetQuery(
    Guid ExamSubjectId,
    Guid SectionId) : IQuery<MarkSheetDto>;

public class GetOrCreateMarkSheetQueryHandler : IQueryHandler<GetOrCreateMarkSheetQuery, MarkSheetDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ISubjectDirectory? _subjectDirectory;

    public GetOrCreateMarkSheetQueryHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        IStudentDirectory studentDirectory,
        ISubjectDirectory? subjectDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _studentDirectory = studentDirectory;
        _subjectDirectory = subjectDirectory;
    }

    public async Task<Result<MarkSheetDto>> HandleAsync(GetOrCreateMarkSheetQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var examSubject = await _db.ExamSubjects
            .FirstOrDefaultAsync(es => es.Id == query.ExamSubjectId && es.TenantId == tenantId.Value, cancellationToken);

        if (examSubject == null)
        {
            return Result<MarkSheetDto>.Failure(Error.NotFound("EXAM_SUBJECT_NOT_FOUND", "Exam subject not found."));
        }

        var exam = await _db.Exams
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == examSubject.ExamId && e.TenantId == tenantId.Value, cancellationToken);

        bool isElectiveSubject = false;
        if (_subjectDirectory is not null)
        {
            var classSubjects = await _subjectDirectory.GetSubjectsForClassAsync(
                tenantId.Value, examSubject.ClassRoomId, cancellationToken);
            var matched = classSubjects.FirstOrDefault(s => s.Id == examSubject.SubjectId);
            if (matched is not null)
            {
                isElectiveSubject = matched.IsElective;
            }
            else
            {
                var sub = await _subjectDirectory.GetSubjectByIdAsync(tenantId.Value, examSubject.SubjectId, cancellationToken);
                isElectiveSubject = sub?.IsElective ?? false;
            }
        }

        var sectionStudents = await _studentDirectory.GetStudentsBySectionAsync(tenantId.Value, query.SectionId, cancellationToken);
        HashSet<Guid>? enrolledElectiveStudentIds = null;
        if (isElectiveSubject && sectionStudents.Count > 0)
        {
            var electivesMap = await _studentDirectory.GetStudentElectiveSubjectIdsAsync(
                tenantId.Value,
                sectionStudents.Select(s => s.Id).ToList(),
                exam?.AcademicYearId,
                cancellationToken);
            enrolledElectiveStudentIds = sectionStudents
                .Where(s => electivesMap.TryGetValue(s.Id, out var subs) && subs.Contains(examSubject.SubjectId))
                .Select(s => s.Id)
                .ToHashSet();
        }

        var sheet = await _db.MarkSheets
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s => s.ExamSubjectId == query.ExamSubjectId &&
                                      s.SectionId == query.SectionId &&
                                      s.TenantId == tenantId.Value, cancellationToken);

        var gradeScale = await _db.GradeScales
            .FirstOrDefaultAsync(g => g.TenantId == tenantId.Value && g.IsDefault, cancellationToken)
            ?? GradeScale.Create(tenantId.Value, "CBSE", GradeScaleType.Letter, true);

        if (sheet == null)
        {
            // Initialize new Draft sheet with eligible section students (compulsory = all, elective = opted only)
            sheet = MarkSheet.Create(tenantId.Value, query.ExamSubjectId, query.SectionId);
            var targetStudents = enrolledElectiveStudentIds is null
                ? sectionStudents
                : sectionStudents.Where(s => enrolledElectiveStudentIds.Contains(s.Id)).ToList();

            if (targetStudents.Count > 0)
            {
                foreach (var student in targetStudents)
                {
                    var entry = MarkEntry.Create(tenantId.Value, sheet.Id, student.Id, null, false, false, null);
                    sheet.AddEntry(entry);
                    await _db.MarkEntries.AddAsync(entry, cancellationToken);
                }

                await _db.MarkSheets.AddAsync(sheet, cancellationToken);
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
        else if (enrolledElectiveStudentIds is not null)
        {
            // Ensure any newly enrolled elective student also gets a MarkEntry row
            var existingStudentIds = sheet.Entries.Select(e => e.StudentId).ToHashSet();
            var added = false;
            foreach (var studentId in enrolledElectiveStudentIds.Where(id => !existingStudentIds.Contains(id)))
            {
                var entry = MarkEntry.Create(tenantId.Value, sheet.Id, studentId, null, false, false, null);
                sheet.AddEntry(entry);
                await _db.MarkEntries.AddAsync(entry, cancellationToken);
                added = true;
            }
            if (added)
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        var entriesDto = new List<MarkEntryDto>();
        foreach (var entry in sheet.Entries)
        {
            if (enrolledElectiveStudentIds is not null && !enrolledElectiveStudentIds.Contains(entry.StudentId))
            {
                continue;
            }

            var student = await _studentDirectory.GetStudentByIdAsync(tenantId.Value, entry.StudentId, cancellationToken);
            decimal pct = entry.MarksObtained.HasValue && examSubject.MaxMarks > 0
                ? (entry.MarksObtained.Value / examSubject.MaxMarks) * 100m
                : 0m;
            var (gradeLabel, gradePoint) = gradeScale.GetGrade(pct);

            entriesDto.Add(new MarkEntryDto(
                entry.Id,
                entry.MarkSheetId,
                entry.StudentId,
                student?.AdmissionNumber ?? "ADM",
                student?.FullName ?? "Student",
                entry.MarksObtained,
                entry.IsAbsent,
                entry.IsExempt,
                entry.Remarks,
                entry.Version,
                gradeLabel,
                gradePoint));
        }

        var dto = new MarkSheetDto(
            sheet.Id,
            sheet.ExamSubjectId,
            sheet.SectionId,
            sheet.Status.ToString(),
            sheet.Version,
            sheet.SubmittedByUserId,
            sheet.SubmittedAt,
            sheet.ApprovedByUserId,
            sheet.ApprovedAt,
            sheet.PublishedByUserId,
            sheet.PublishedAt,
            sheet.ReopenedByUserId,
            sheet.ReopenedAt,
            sheet.ReopenReason,
            examSubject.MaxMarks,
            examSubject.PassingMarks,
            entriesDto);

        return Result<MarkSheetDto>.Success(dto);
    }
}

public record GetStudentResultsQuery(Guid StudentId) : IQuery<List<StudentSubjectResultDto>>;

public class GetStudentResultsQueryHandler : IQueryHandler<GetStudentResultsQuery, List<StudentSubjectResultDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetStudentResultsQueryHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<List<StudentSubjectResultDto>>> HandleAsync(GetStudentResultsQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<StudentSubjectResultDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (!await AcademicsAccessHelper.CanAccessStudentAsync(tenantId.Value, query.StudentId, _currentUser, _userDirectory, _guardianLinks, cancellationToken))
        {
            return Result<List<StudentSubjectResultDto>>.Failure(Error.Forbidden("ACCESS_DENIED", "You do not have access to this student's results."));
        }

        // Only published mark sheets are visible to students and guardians per ACA-011
        var publishedSheets = await _db.MarkSheets
            .Include(s => s.Entries)
            .Where(s => s.TenantId == tenantId.Value && s.Status == MarkSheetStatus.Published)
            .ToListAsync(cancellationToken);

        var gradeScale = await _db.GradeScales
            .FirstOrDefaultAsync(g => g.TenantId == tenantId.Value && g.IsDefault, cancellationToken)
            ?? GradeScale.Create(tenantId.Value, "CBSE", GradeScaleType.Letter, true);

        var results = new List<StudentSubjectResultDto>();

        foreach (var sheet in publishedSheets)
        {
            var entry = sheet.Entries.FirstOrDefault(e => e.StudentId == query.StudentId);
            if (entry == null) continue;

            var examSubject = await _db.ExamSubjects
                .Include(es => es.Exam)
                .FirstOrDefaultAsync(es => es.Id == sheet.ExamSubjectId && es.TenantId == tenantId.Value, cancellationToken);

            if (examSubject == null) continue;

            decimal maxMarks = examSubject.MaxMarks;
            decimal? obtained = entry.MarksObtained;
            decimal pct = obtained.HasValue && maxMarks > 0 ? (obtained.Value / maxMarks) * 100m : 0m;
            var (gradeLabel, _) = gradeScale.GetGrade(pct);

            results.Add(new StudentSubjectResultDto(
                examSubject.ExamId,
                examSubject.Exam?.Name ?? "Exam",
                examSubject.SubjectId,
                $"Subject-{examSubject.SubjectId.ToString()[..6]}",
                maxMarks,
                obtained,
                entry.IsAbsent,
                entry.IsExempt,
                gradeLabel,
                pct));
        }

        return Result<List<StudentSubjectResultDto>>.Success(results);
    }
}

public record GetReportCardsQuery(Guid StudentId) : IQuery<List<ReportCardSummaryDto>>;

public class GetReportCardsQueryHandler : IQueryHandler<GetReportCardsQuery, List<ReportCardSummaryDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetReportCardsQueryHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<List<ReportCardSummaryDto>>> HandleAsync(GetReportCardsQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<ReportCardSummaryDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (!await AcademicsAccessHelper.CanAccessStudentAsync(tenantId.Value, query.StudentId, _currentUser, _userDirectory, _guardianLinks, cancellationToken))
        {
            return Result<List<ReportCardSummaryDto>>.Failure(Error.Forbidden("ACCESS_DENIED", "You do not have access to this student's report cards."));
        }

        var cards = await _db.ReportCards
            .Where(r => r.TenantId == tenantId.Value &&
                        r.StudentId == query.StudentId &&
                        r.Status == ReportCardStatus.Published)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        var list = new List<ReportCardSummaryDto>();
        foreach (var c in cards)
        {
            var exam = c.ExamId.HasValue ? await _db.Exams.FirstOrDefaultAsync(e => e.Id == c.ExamId.Value, cancellationToken) : null;
            list.Add(new ReportCardSummaryDto(
                c.Id,
                c.StudentId,
                c.AcademicYearId,
                c.ExamId,
                exam?.Name ?? "Term Report",
                c.Version,
                c.TotalMarksObtained,
                c.MaxPossibleMarks,
                c.Percentage,
                c.OverallGrade,
                c.Rank,
                c.Status.ToString(),
                c.PublishedAt,
                c.FirstReadAt));
        }

        return Result<List<ReportCardSummaryDto>>.Success(list);
    }
}

public record GetReportCardDownloadQuery(
    Guid ReportCardId,
    string Language = "en") : IQuery<(byte[] FileBytes, string FileName)>;

public class GetReportCardDownloadQueryHandler : IQueryHandler<GetReportCardDownloadQuery, (byte[] FileBytes, string FileName)>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IReportCardPdfGenerator _pdfGenerator;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ITenantService _tenantService;
    private readonly ISchoolStructureDirectory _schoolStructureDirectory;
    private readonly ISubjectDirectory _subjectDirectory;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;
    private readonly ISchoolSignatureService? _signatureService;
    private readonly IStaffSignatureService? _staffSignatureService;

    public GetReportCardDownloadQueryHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IReportCardPdfGenerator pdfGenerator,
        IStudentDirectory studentDirectory,
        ITenantService tenantService,
        ISchoolStructureDirectory schoolStructureDirectory,
        ISubjectDirectory subjectDirectory,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null,
        ISchoolSignatureService? signatureService = null,
        IStaffSignatureService? staffSignatureService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _pdfGenerator = pdfGenerator;
        _studentDirectory = studentDirectory;
        _tenantService = tenantService;
        _schoolStructureDirectory = schoolStructureDirectory;
        _subjectDirectory = subjectDirectory;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
        _signatureService = signatureService;
        _staffSignatureService = staffSignatureService;
    }

    public async Task<Result<(byte[] FileBytes, string FileName)>> HandleAsync(GetReportCardDownloadQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var card = await _db.ReportCards.FirstOrDefaultAsync(
            c => c.Id == query.ReportCardId && c.TenantId == tenantId.Value,
            cancellationToken);

        if (card == null)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(Error.NotFound("REPORT_CARD_NOT_FOUND", "Report card not found."));
        }

        var isRestrictedCaller = !string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
                                 !string.Equals(_currentUser.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase) &&
                                 !string.Equals(_currentUser.Role, "Teacher", StringComparison.OrdinalIgnoreCase);
        if (isRestrictedCaller && card.Status != ReportCardStatus.Published)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(
                Error.NotFound("REPORT_CARD_NOT_FOUND", "Report card not found."));
        }

        if (!await AcademicsAccessHelper.CanAccessStudentAsync(tenantId.Value, card.StudentId, _currentUser, _userDirectory, _guardianLinks, cancellationToken))
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(Error.Forbidden("ACCESS_DENIED", "You do not have access to this report card."));
        }

        // ACA-010: Record read receipt when guardian or student opens
        var userId = _currentUser.UserId ?? Guid.Empty;
        card.MarkAsRead(userId, DateTimeOffset.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        var student = await _studentDirectory.GetStudentByIdAsync(tenantId.Value, card.StudentId, cancellationToken);
        if (student is null)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(
                Error.NotFound("STUDENT_NOT_FOUND", "Student record for this report card was not found."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId.Value, cancellationToken);
        var exam = card.ExamId.HasValue
            ? await _db.Exams
                .Include(e => e.Subjects)
                .FirstOrDefaultAsync(e => e.TenantId == tenantId.Value && e.Id == card.ExamId.Value, cancellationToken)
            : null;
        var subjectIds = exam?.Subjects.Select(subject => subject.Id).ToList() ?? [];
        var markSheets = subjectIds.Count == 0
            ? new List<MarkSheet>()
            : await _db.MarkSheets
                .AsNoTracking()
                .Include(sheet => sheet.Entries)
                .Where(sheet => sheet.TenantId == tenantId.Value &&
                                sheet.SectionId == student.SectionId &&
                                subjectIds.Contains(sheet.ExamSubjectId) &&
                                sheet.Status == MarkSheetStatus.Published)
                .ToListAsync(cancellationToken);
        var sheetsBySubject = markSheets.ToDictionary(sheet => sheet.ExamSubjectId);
        var subjectCatalog = await _subjectDirectory.GetSubjectsAsync(tenantId.Value, cancellationToken);
        var subjectsById = subjectCatalog.ToDictionary(subject => subject.Id);
        var gradeScale = await _db.GradeScales
            .AsNoTracking()
            .FirstOrDefaultAsync(scale => scale.TenantId == tenantId.Value && scale.IsDefault, cancellationToken)
            ?? GradeScale.Create(tenantId.Value, "CBSE", GradeScaleType.Letter, true);
        var scores = new List<ReportCardSubjectScoreDto>();
        var orderedExamSubjects = exam is null
            ? Enumerable.Empty<ExamSubject>()
            : exam.Subjects.OrderBy(subject => subject.DisplayOrder);
        foreach (var examSubject in orderedExamSubjects)
        {
            sheetsBySubject.TryGetValue(examSubject.Id, out var sheet);
            var entry = sheet?.Entries.FirstOrDefault(mark => mark.StudentId == student.Id);
            subjectsById.TryGetValue(examSubject.SubjectId, out var subject);
            var subjectName = subject?.Name ?? $"Subject-{examSubject.SubjectId.ToString()[..6]}";
            var subjectCode = subject?.Code ?? "SUB";

            if (entry is null)
            {
                scores.Add(new ReportCardSubjectScoreDto(
                    subjectName, subjectCode, examSubject.MaxMarks, examSubject.PassingMarks,
                    null, false, false, "-", null, null, IsPending: true));
                continue;
            }

            var percentage = entry.MarksObtained.HasValue && examSubject.MaxMarks > 0
                ? entry.MarksObtained.Value / examSubject.MaxMarks * 100m
                : 0m;
            string gradeLabel;
            decimal? gradePoint;
            if (entry.IsAbsent)
            {
                gradeLabel = "AB";
                gradePoint = 0m;
            }
            else if (entry.IsExempt)
            {
                gradeLabel = "EX";
                gradePoint = null;
            }
            else
            {
                var grade = gradeScale.GetGrade(percentage);
                gradeLabel = grade.GradeLabel;
                gradePoint = grade.GradePoint;
            }
            scores.Add(new ReportCardSubjectScoreDto(
                subjectName, subjectCode, examSubject.MaxMarks, examSubject.PassingMarks,
                entry.MarksObtained, entry.IsAbsent, entry.IsExempt, gradeLabel, gradePoint, entry.Remarks));
        }

        var structure = await _schoolStructureDirectory.GetLabelsAsync(
            tenantId.Value, student.ClassRoomId, student.SectionId, card.AcademicYearId, cancellationToken);

        var detail = new ReportCardDetailDto(
            card.Id,
            card.StudentId,
            student.FullName,
            student.AdmissionNumber,
            student.RollNumber ?? "N/A",
            structure?.ClassName ?? "—",
            structure?.SectionName ?? "—",
            school?.Name ?? "Vidyalaya School",
            school?.Board ?? "CBSE",
            structure?.AcademicYearName ?? "—",
            exam?.Name ?? "Examination",
            card.Version,
            scores,
            card.TotalMarksObtained,
            card.MaxPossibleMarks,
            card.Percentage,
            card.OverallGrade,
            card.Rank,
            card.AttendanceDaysTotal,
            card.AttendanceDaysPresent,
            card.AttendancePercentage,
            card.TeacherRemarks,
            null,
            card.PublishedAt,
            card.FirstReadAt);

        var schoolSigs = _signatureService is not null
            ? await _signatureService.GetSignatureBytesAsync(tenantId.Value, cancellationToken)
            : null;
        var teacherSig = _staffSignatureService is not null
            ? await _staffSignatureService.GetClassTeacherSignatureAsync(tenantId.Value, student.SectionId, cancellationToken)
            : null;
        var pdfSigs = (schoolSigs is null && teacherSig is null)
            ? null
            : new PdfSignatureAssets(
                ClassTeacherSignature: teacherSig?.SignatureBytes,
                ClassTeacherName: teacherSig?.FullName,
                PrincipalSignature: schoolSigs?.PrincipalSignature,
                PrincipalName: schoolSigs?.PrincipalName,
                SchoolSeal: schoolSigs?.SchoolSeal);

        var bytes = _pdfGenerator.GeneratePdf(detail, query.Language, pdfSigs);
        var fileName = $"ReportCard_{student.AdmissionNumber}_{exam?.Code ?? "EXAM"}.pdf";

        return Result<(byte[] FileBytes, string FileName)>.Success((bytes, fileName));
    }
}

internal static class AcademicsAccessHelper
{
    public static async Task<bool> CanAccessStudentAsync(
        Guid tenantId,
        Guid studentId,
        ICurrentUser? currentUser,
        IUserDirectory? userDirectory,
        IGuardianLinks? guardianLinks,
        CancellationToken cancellationToken)
    {
        if (currentUser is null || !currentUser.IsAuthenticated)
        {
            return currentUser is null;
        }

        if (string.Equals(currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(currentUser.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(currentUser.Role, "Teacher", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!currentUser.UserId.HasValue || userDirectory is null || guardianLinks is null)
        {
            return false;
        }

        var mobile = await userDirectory.GetUserMobileAsync(currentUser.UserId.Value, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(mobile))
        {
            return false;
        }

        var linked = await guardianLinks.GetLinkedStudentsForGuardianMobileAsync(tenantId, mobile, cancellationToken).ConfigureAwait(false);
        return linked.Any(s => s.StudentId == studentId);
    }
}
