using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Attendance.Contracts;
using School.Records.Contracts;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Contracts;

namespace School.Academics.Infrastructure.Services;

public class SessionAcademicsService : ISessionAcademicsService
{
    private readonly IAcademicsDbContext _db;
    private readonly IStudentDirectory _studentDirectory;
    private readonly IAttendanceService _attendanceService;
    private readonly ISystemScope _systemScope;
    private readonly ISubjectDirectory? _subjectDirectory;

    public SessionAcademicsService(
        IAcademicsDbContext db,
        IStudentDirectory studentDirectory,
        IAttendanceService attendanceService,
        ISystemScope systemScope,
        ISubjectDirectory? subjectDirectory = null)
    {
        _db = db;
        _studentDirectory = studentDirectory;
        _attendanceService = attendanceService;
        _systemScope = systemScope;
        _subjectDirectory = subjectDirectory;
    }

    public async Task<List<SectionAnnualStudentSummaryDto>> GetSectionAnnualSummariesAsync(
        Guid tenantId,
        Guid academicYearId,
        Guid sectionId,
        CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin($"SessionAcademicsService.GetSectionAnnualSummariesAsync: tenant={tenantId}, section={sectionId}");

        var students = await _studentDirectory.GetStudentsBySectionAsync(tenantId, sectionId, cancellationToken);
        if (students.Count == 0)
        {
            return [];
        }

        var examIds = await _db.Exams
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.AcademicYearId == academicYearId)
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);

        var classRoomId = students[0].ClassRoomId;
        var examSubjects = await _db.ExamSubjects
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(es => es.TenantId == tenantId &&
                         examIds.Contains(es.ExamId) &&
                         es.ClassRoomId == classRoomId)
            .Select(es => new { es.Id, es.SubjectId, es.MaxMarks })
            .ToListAsync(cancellationToken);

        var examSubjectIds = examSubjects.Select(es => es.Id).ToList();
        var maxMarksByExamSubject = examSubjects.ToDictionary(es => es.Id, es => es.MaxMarks);
        var subjectByExamSubject = examSubjects.ToDictionary(es => es.Id, es => es.SubjectId);

        var electiveFlagBySubject = _subjectDirectory is not null
            ? (await _subjectDirectory.GetSubjectsForClassAsync(tenantId, classRoomId, cancellationToken))
                .ToDictionary(s => s.Id, s => s.IsElective)
            : new Dictionary<Guid, bool>();

        var studentIds = students.Select(s => s.Id).ToHashSet();
        var electivesByStudent = await _studentDirectory.GetStudentElectiveSubjectIdsAsync(
            tenantId, studentIds, academicYearId, cancellationToken);

        var publishedExamSubjectIds = await _db.MarkSheets
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(ms => ms.TenantId == tenantId &&
                         ms.SectionId == sectionId &&
                         examSubjectIds.Contains(ms.ExamSubjectId) &&
                         ms.Status == MarkSheetStatus.Published)
            .Select(ms => ms.ExamSubjectId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var publishedSet = publishedExamSubjectIds.ToHashSet();

        var entries = await _db.MarkEntries
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(me => me.MarkSheet)
            .Where(me => me.TenantId == tenantId &&
                         studentIds.Contains(me.StudentId) &&
                         me.MarkSheet != null &&
                         me.MarkSheet.Status == MarkSheetStatus.Published &&
                         me.MarkSheet.SectionId == sectionId &&
                         examSubjectIds.Contains(me.MarkSheet.ExamSubjectId))
            .ToListAsync(cancellationToken);

        var entriesByStudent = entries.GroupBy(e => e.StudentId).ToDictionary(g => g.Key, g => g.ToList());

        var rawList = new List<(Guid StudentId, string Name, string AdmNo, decimal Obtained, decimal Max, decimal Pct, decimal AttPct, string Outcome)>();

        foreach (var s in students)
        {
            electivesByStudent.TryGetValue(s.Id, out var studentElectives);
            var applicableExamSubjectIds = examSubjects
                .Where(es => !(electiveFlagBySubject.TryGetValue(es.SubjectId, out var isElective) &&
                               isElective &&
                               (studentElectives is null || !studentElectives.Contains(es.SubjectId))))
                .Select(es => es.Id)
                .ToList();
            var applicableSet = applicableExamSubjectIds.ToHashSet();

            decimal obtained = 0m;
            decimal maxTotal = 0m;
            if (entriesByStudent.TryGetValue(s.Id, out var sEntries))
            {
                foreach (var entry in sEntries)
                {
                    if (entry.MarkSheet is null || !applicableSet.Contains(entry.MarkSheet.ExamSubjectId)) continue;
                    var max = maxMarksByExamSubject.TryGetValue(entry.MarkSheet.ExamSubjectId, out var m)
                        ? m
                        : 100m;
                    maxTotal += max;
                    if (!entry.IsAbsent && entry.MarksObtained.HasValue)
                    {
                        obtained += entry.MarksObtained.Value;
                    }
                }
            }

            var pct = maxTotal > 0 ? Math.Round((obtained / maxTotal) * 100m, 2) : 0m;
            var attSummary = await _attendanceService.GetStudentAttendanceSummaryAsync(tenantId, s.Id, cancellationToken);
            var attPct = (decimal)(attSummary?.AttendancePercentage ?? 100.0);

            var allApplicablePublished = applicableExamSubjectIds.Count > 0 &&
                                         applicableExamSubjectIds.All(publishedSet.Contains);
            var hasEveryPublishedMark = HasEntriesForAllExamSubjects(entriesByStudent, s.Id, applicableExamSubjectIds);
            var outcome = !allApplicablePublished || !hasEveryPublishedMark
                ? "Incomplete"
                : (pct >= 33m && attPct >= 75m) ? "Promote" : "Detain";
            rawList.Add((s.Id, s.FullName, s.AdmissionNumber, obtained, maxTotal, pct, attPct, outcome));
        }

        // Rank by AnnualPercentage descending, alphabetical tie-break
        var ranked = rawList
            .OrderByDescending(x => x.Pct)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Select((x, idx) => new SectionAnnualStudentSummaryDto(
                x.StudentId,
                x.Name,
                x.AdmNo,
                x.Obtained,
                x.Max,
                x.Pct,
                x.AttPct,
                x.Outcome,
                idx + 1))
            .ToList();

        return ranked;
    }

    private static bool HasEntriesForAllExamSubjects(
        IReadOnlyDictionary<Guid, List<MarkEntry>> entriesByStudent,
        Guid studentId,
        IReadOnlyCollection<Guid> examSubjectIds)
    {
        if (!entriesByStudent.TryGetValue(studentId, out var entries))
        {
            return false;
        }

        var studentExamSubjectIds = entries
            .Where(entry => entry.MarkSheet is not null)
            .Select(entry => entry.MarkSheet!.ExamSubjectId)
            .ToHashSet();
        return examSubjectIds.All(studentExamSubjectIds.Contains);
    }
}
