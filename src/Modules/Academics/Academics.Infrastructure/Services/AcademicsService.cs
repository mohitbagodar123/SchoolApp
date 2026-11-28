using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts;
using School.Academics.Contracts.DTOs;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.SharedKernel.MultiTenancy;

namespace School.Academics.Infrastructure.Services;

public class AcademicsService : IAcademicsService
{
    private readonly IAcademicsDbContext _db;
    private readonly ISystemScope _systemScope;

    public AcademicsService(IAcademicsDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<List<ReportCardSummaryDto>> GetStudentReportCardsAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Student Report Cards lookup");

        var cards = await _db.ReportCards
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.StudentId == studentId && r.Status == ReportCardStatus.Published)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        var list = new List<ReportCardSummaryDto>();
        foreach (var c in cards)
        {
            var exam = c.ExamId.HasValue ? await _db.Exams.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(e => e.Id == c.ExamId.Value, cancellationToken) : null;
            list.Add(new ReportCardSummaryDto(
                c.Id,
                c.StudentId,
                c.AcademicYearId,
                c.ExamId,
                exam?.Name ?? "Term Examination",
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

        return list;
    }

    public async Task<List<StudentSubjectResultDto>> GetStudentResultsTrendAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Student Results Trend lookup");

        var publishedSheets = await _db.MarkSheets
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.Entries)
            .Where(s => s.TenantId == tenantId && s.Status == MarkSheetStatus.Published)
            .ToListAsync(cancellationToken);

        var gradeScale = await _db.GradeScales
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.TenantId == tenantId && g.IsDefault, cancellationToken)
            ?? GradeScale.Create(tenantId, "CBSE", GradeScaleType.Letter, true);

        var list = new List<StudentSubjectResultDto>();

        foreach (var sheet in publishedSheets)
        {
            var entry = sheet.Entries.FirstOrDefault(e => e.StudentId == studentId);
            if (entry == null) continue;

            var examSubject = await _db.ExamSubjects
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(es => es.Exam)
                .FirstOrDefaultAsync(es => es.Id == sheet.ExamSubjectId && es.TenantId == tenantId, cancellationToken);

            if (examSubject == null) continue;

            decimal maxMarks = examSubject.MaxMarks;
            decimal? obtained = entry.MarksObtained;
            decimal pct = obtained.HasValue && maxMarks > 0 ? (obtained.Value / maxMarks) * 100m : 0m;
            var (gradeLabel, _) = gradeScale.GetGrade(pct);

            list.Add(new StudentSubjectResultDto(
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

        return list;
    }

    public async Task<ReportCardDetailDto?> GetReportCardDetailAsync(Guid tenantId, Guid reportCardId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Report Card Detail lookup");

        var card = await _db.ReportCards
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reportCardId && r.TenantId == tenantId, cancellationToken);

        if (card == null) return null;

        var exam = card.ExamId.HasValue ? await _db.Exams.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(e => e.Id == card.ExamId.Value, cancellationToken) : null;

        return new ReportCardDetailDto(
            card.Id,
            card.StudentId,
            "Student",
            "ADM",
            "N/A",
            "Class",
            "Section",
            "Vidyalaya School",
            "CBSE",
            "2026-2027",
            exam?.Name ?? "Term Examination",
            card.Version,
            [],
            card.TotalMarksObtained,
            card.MaxPossibleMarks,
            card.Percentage,
            card.OverallGrade,
            card.Rank,
            card.AttendanceDaysTotal,
            card.AttendanceDaysPresent,
            card.AttendancePercentage,
            card.TeacherRemarks,
            "Promoted to next grade.",
            card.PublishedAt,
            card.FirstReadAt);
    }

    public async Task<PendingMarkSheetsDto> GetPendingMarkSheetsSummaryAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Pending MarkSheets summary lookup");

        var sheets = await _db.MarkSheets
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        int drafts = sheets.Count(m => m.Status == MarkSheetStatus.Draft);
        int submitted = sheets.Count(m => m.Status == MarkSheetStatus.Submitted);
        int approved = sheets.Count(m => m.Status == MarkSheetStatus.Approved);

        return new PendingMarkSheetsDto(drafts, submitted, approved);
    }
}
