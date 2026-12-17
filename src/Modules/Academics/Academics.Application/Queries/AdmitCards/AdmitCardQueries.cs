using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Academics.Application.Queries.AdmitCards;

public record GetAdmitCardDataQuery(
    Guid ExamId,
    Guid SectionId,
    Guid? StudentId = null) : IQuery<List<StudentAdmitCardDto>>;

public class GetAdmitCardDataQueryHandler : IQueryHandler<GetAdmitCardDataQuery, List<StudentAdmitCardDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ISubjectDirectory _subjectDirectory;
    private readonly ITenantService _tenantService;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetAdmitCardDataQueryHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        IStudentDirectory studentDirectory,
        ISubjectDirectory subjectDirectory,
        ITenantService tenantService,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _studentDirectory = studentDirectory;
        _subjectDirectory = subjectDirectory;
        _tenantService = tenantService;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<List<StudentAdmitCardDto>>> HandleAsync(GetAdmitCardDataQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<StudentAdmitCardDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        // 1. Get Exam
        var exam = await _db.Exams
            .AsNoTracking()
            .Include(e => e.Subjects)
            .FirstOrDefaultAsync(e => e.TenantId == tenantId.Value && e.Id == query.ExamId, cancellationToken);

        if (exam == null)
        {
            return Result<List<StudentAdmitCardDto>>.Failure(Error.NotFound("EXAM_NOT_FOUND", "Examination record not found."));
        }

        // 2. School info
        var school = await _tenantService.GetSchoolByIdAsync(tenantId.Value, cancellationToken);
        var schoolName = school?.Name ?? "Delhi Public School";
        var schoolBoard = school?.Board ?? "CBSE";
        var schoolCode = school?.Code ?? "DPS001";

        // 3. Subjects Catalog
        var subjects = await _subjectDirectory.GetSubjectsAsync(tenantId.Value, cancellationToken);
        var subMap = subjects.ToDictionary(s => s.Id, s => s);

        // 4. Get Students (scoped to linked children when caller is Parent)
        var allowedStudentIds = await ParentAdmitScopeHelper.ResolveAllowedStudentIdsAsync(
            tenantId.Value, _currentUser, _userDirectory, _guardianLinks, cancellationToken);

        var studentDtos = await _studentDirectory.GetStudentsBySectionAsync(tenantId.Value, query.SectionId, cancellationToken);

        if (allowedStudentIds is not null)
        {
            studentDtos = studentDtos.Where(s => allowedStudentIds.Contains(s.Id)).ToList();
        }

        if (query.StudentId.HasValue)
        {
            studentDtos = studentDtos.Where(s => s.Id == query.StudentId.Value).ToList();
        }

        var targetClassRoomId = studentDtos.FirstOrDefault()?.ClassRoomId;

        // 5. Build Exam Schedule per student (filtering electives to each student's selections)
        var classSubjectsCatalog = targetClassRoomId.HasValue
            ? await _subjectDirectory.GetSubjectsForClassAsync(tenantId.Value, targetClassRoomId.Value, cancellationToken)
            : subjects;
        var electiveFlagBySubject = classSubjectsCatalog.ToDictionary(s => s.Id, s => s.IsElective);

        var electivesByStudent = await _studentDirectory.GetStudentElectiveSubjectIdsAsync(
            tenantId.Value,
            studentDtos.Select(s => s.Id).ToList(),
            exam.AcademicYearId,
            cancellationToken);

        var classSubjects = targetClassRoomId.HasValue
            ? exam.Subjects.Where(s => s.ClassRoomId == targetClassRoomId.Value).ToList()
            : [];
        var examSubjects = (classSubjects.Count > 0 ? classSubjects : exam.Subjects.ToList())
            .OrderBy(s => s.ExamDate ?? exam.StartDate)
            .ThenBy(s => s.DisplayOrder)
            .ToList();

        var baseDate = exam.StartDate;

        // 6. Standard Instructions
        var instructions = new List<string>
        {
            "Candidates must report to the examination hall 15 minutes prior to the scheduled start time.",
            "Possession of mobile phones, smartwatches, calculators, or unauthorized materials will result in immediate disqualification.",
            "This original Admit Card must be displayed on the candidate's desk throughout the examination.",
            "Write the Admission Number and Roll Number accurately on the answer booklet.",
            "No candidate will be permitted to leave the examination room before half-time has elapsed.",
        };

        var result = studentDtos.Select(s =>
        {
            electivesByStudent.TryGetValue(s.Id, out var studentElectives);
            var scheduleItems = new List<ExamScheduleItemDto>();
            int dayOffset = 0;

            foreach (var es in examSubjects)
            {
                var isElective = electiveFlagBySubject.TryGetValue(es.SubjectId, out var eFlag)
                    ? eFlag
                    : (subMap.TryGetValue(es.SubjectId, out var catSub) && catSub.IsElective);

                if (isElective && (studentElectives is null || !studentElectives.Contains(es.SubjectId)))
                {
                    dayOffset++;
                    continue;
                }

                subMap.TryGetValue(es.SubjectId, out var subInfo);
                var subName = subInfo?.Name ?? "Subject";
                var subCode = subInfo?.Code ?? "";
                var examDate = es.ExamDate ?? baseDate.AddDays(dayOffset * 2);
                var dayName = examDate.DayOfWeek.ToString();
                var dateStr = $"{examDate.Day:00}/{examDate.Month:00}/{examDate.Year}";
                var timing = (!string.IsNullOrWhiteSpace(es.StartTime) && !string.IsNullOrWhiteSpace(es.EndTime))
                    ? $"{es.StartTime} - {es.EndTime}"
                    : "09:00 AM - 12:00 PM";
                var room = !string.IsNullOrWhiteSpace(es.RoomNumber) ? es.RoomNumber : "Hall A";

                scheduleItems.Add(new ExamScheduleItemDto(
                    subName,
                    subCode,
                    dateStr,
                    dayName,
                    timing,
                    room,
                    es.MaxMarks));

                dayOffset++;
            }

            return new StudentAdmitCardDto(
                s.Id,
                s.FullName,
                s.AdmissionNumber,
                s.RollNumber ?? "N/A",
                "Class 10 - Section A",
                null,
                null,
                "Mr. Vikram Sharma",
                s.PhotoUrl,
                schoolName,
                schoolBoard,
                schoolCode,
                exam.Name,
                exam.Code,
                "2026-2027",
                scheduleItems,
                instructions);
        }).ToList();

        return Result<List<StudentAdmitCardDto>>.Success(result);
    }
}

public record DownloadAdmitCardsPdfQuery(
    Guid ExamId,
    Guid SectionId,
    Guid? StudentId = null,
    string Language = "en") : IQuery<(byte[] FileBytes, string FileName)>;

public class DownloadAdmitCardsPdfQueryHandler : IQueryHandler<DownloadAdmitCardsPdfQuery, (byte[] FileBytes, string FileName)>
{
    private readonly IQueryDispatcher _queryDispatcher;
    private readonly IAdmitCardPdfGenerator _pdfGenerator;
    private readonly ITenantContext _tenantContext;
    private readonly ISchoolSignatureService? _signatureService;
    private readonly IStaffSignatureService? _staffSignatureService;

    public DownloadAdmitCardsPdfQueryHandler(
        IQueryDispatcher queryDispatcher,
        IAdmitCardPdfGenerator pdfGenerator,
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

    public async Task<Result<(byte[] FileBytes, string FileName)>> HandleAsync(DownloadAdmitCardsPdfQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var dataResult = await _queryDispatcher.QueryAsync(
            new GetAdmitCardDataQuery(query.ExamId, query.SectionId, query.StudentId), cancellationToken);

        if (!dataResult.IsSuccess)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(dataResult.Error);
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
                    SchoolSeal: schoolSigs?.SchoolSeal,
                    ExamControllerSignature: schoolSigs?.ExamControllerSignature,
                    ExamControllerName: schoolSigs?.ExamControllerName);
            }
        }

        var bytes = _pdfGenerator.GenerateAdmitCardPdf(dataResult.Value, query.Language, pdfSigs);
        var fileName = query.StudentId.HasValue
            ? $"AdmitCard_{dataResult.Value.FirstOrDefault()?.AdmissionNumber ?? "Student"}.pdf"
            : $"AdmitCards_Section_{query.SectionId}.pdf";

        return Result<(byte[] FileBytes, string FileName)>.Success((bytes, fileName));
    }
}

public record GetStudentIdCardsDataQuery(
    Guid SectionId,
    Guid? StudentId = null) : IQuery<List<StudentIdCardDto>>;

public class GetStudentIdCardsDataQueryHandler : IQueryHandler<GetStudentIdCardsDataQuery, List<StudentIdCardDto>>
{
    private readonly ITenantContext _tenantContext;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ITenantService _tenantService;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetStudentIdCardsDataQueryHandler(
        ITenantContext tenantContext,
        IStudentDirectory studentDirectory,
        ITenantService tenantService,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _tenantContext = tenantContext;
        _studentDirectory = studentDirectory;
        _tenantService = tenantService;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<List<StudentIdCardDto>>> HandleAsync(GetStudentIdCardsDataQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<StudentIdCardDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId.Value, cancellationToken);
        var schoolName = school?.Name ?? "Delhi Public School";
        var schoolContact = school?.ContactMobile ?? "+91 98765 40001";

        var allowedStudentIds = await ParentAdmitScopeHelper.ResolveAllowedStudentIdsAsync(
            tenantId.Value, _currentUser, _userDirectory, _guardianLinks, cancellationToken);

        var students = await _studentDirectory.GetStudentsBySectionAsync(tenantId.Value, query.SectionId, cancellationToken);
        if (allowedStudentIds is not null)
        {
            students = students.Where(s => allowedStudentIds.Contains(s.Id)).ToList();
        }
        if (query.StudentId.HasValue)
        {
            students = students.Where(s => s.Id == query.StudentId.Value).ToList();
        }

        var cards = students.Select(s => new StudentIdCardDto(
            s.Id,
            s.FullName,
            s.AdmissionNumber,
            s.RollNumber ?? "N/A",
            "Class 10 - Section A",
            "15/08/2010",
            "B+ Positive",
            "+91 98765 43210",
            "Sector 4, Bokaro Steel City 827004",
            schoolName,
            schoolContact,
            "31/03/2027")).ToList();

        return Result<List<StudentIdCardDto>>.Success(cards);
    }
}

public record DownloadStudentIdCardsPdfQuery(
    Guid SectionId,
    Guid? StudentId = null) : IQuery<(byte[] FileBytes, string FileName)>;

public class DownloadStudentIdCardsPdfQueryHandler : IQueryHandler<DownloadStudentIdCardsPdfQuery, (byte[] FileBytes, string FileName)>
{
    private readonly IQueryDispatcher _queryDispatcher;
    private readonly IAdmitCardPdfGenerator _pdfGenerator;
    private readonly ITenantContext _tenantContext;
    private readonly ISchoolSignatureService? _signatureService;

    public DownloadStudentIdCardsPdfQueryHandler(
        IQueryDispatcher queryDispatcher,
        IAdmitCardPdfGenerator pdfGenerator,
        ITenantContext tenantContext,
        ISchoolSignatureService? signatureService = null)
    {
        _queryDispatcher = queryDispatcher;
        _pdfGenerator = pdfGenerator;
        _tenantContext = tenantContext;
        _signatureService = signatureService;
    }

    public async Task<Result<(byte[] FileBytes, string FileName)>> HandleAsync(DownloadStudentIdCardsPdfQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var dataResult = await _queryDispatcher.QueryAsync(
            new GetStudentIdCardsDataQuery(query.SectionId, query.StudentId), cancellationToken);

        if (!dataResult.IsSuccess)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(dataResult.Error);
        }

        PdfSignatureAssets? pdfSigs = null;
        if (_tenantContext.TenantId.HasValue && _signatureService is not null)
        {
            var schoolSigs = await _signatureService.GetSignatureBytesAsync(_tenantContext.TenantId.Value, cancellationToken);
            pdfSigs = new PdfSignatureAssets(
                PrincipalSignature: schoolSigs.PrincipalSignature,
                PrincipalName: schoolSigs.PrincipalName,
                SchoolSeal: schoolSigs.SchoolSeal);
        }

        var bytes = _pdfGenerator.GenerateStudentIdCardPdf(dataResult.Value, pdfSigs);
        var fileName = query.StudentId.HasValue
            ? $"IDCard_{dataResult.Value.FirstOrDefault()?.AdmissionNumber ?? "Student"}.pdf"
            : $"IDCards_Section_{query.SectionId}.pdf";

        return Result<(byte[] FileBytes, string FileName)>.Success((bytes, fileName));
    }
}

internal static class ParentAdmitScopeHelper
{
    public static async Task<HashSet<Guid>?> ResolveAllowedStudentIdsAsync(
        Guid tenantId,
        ICurrentUser? currentUser,
        IUserDirectory? userDirectory,
        IGuardianLinks? guardianLinks,
        CancellationToken cancellationToken)
    {
        if (currentUser is null)
        {
            return null;
        }

        if (!currentUser.IsAuthenticated)
        {
            return [];
        }

        if (string.Equals(currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(currentUser.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(currentUser.Role, "Teacher", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!currentUser.UserId.HasValue || userDirectory is null || guardianLinks is null)
        {
            return [];
        }

        var mobile = await userDirectory.GetUserMobileAsync(currentUser.UserId.Value, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(mobile))
        {
            return [];
        }

        var linked = await guardianLinks.GetLinkedStudentsForGuardianMobileAsync(tenantId, mobile, cancellationToken).ConfigureAwait(false);
        return linked.Select(s => s.StudentId).ToHashSet();
    }
}
