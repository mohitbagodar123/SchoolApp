using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Common;
using School.Attendance.Contracts;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Enums;
using School.SharedKernel.MultiTenancy;

namespace School.Attendance.Application.Services;

public class AttendanceService : IAttendanceService
{
    private readonly IAttendanceDbContext _db;
    private readonly ISystemScope _systemScope;

    public AttendanceService(IAttendanceDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<StudentAttendanceSummaryDto?> GetStudentAttendanceSummaryAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Student Attendance summary lookup");

        var entries = await _db.Entries
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(e => e.Session)
            .Where(e => e.TenantId == tenantId && e.StudentId == studentId)
            .OrderByDescending(e => e.Session.Date)
            .ToListAsync(cancellationToken);

        int present = 0, absent = 0, late = 0, halfDay = 0, excused = 0;
        var history = new List<StudentAttendanceHistoryItemDto>();

        foreach (var entry in entries)
        {
            switch (entry.Status)
            {
                case AttendanceStatus.Present: present++; break;
                case AttendanceStatus.Absent: absent++; break;
                case AttendanceStatus.Late: late++; break;
                case AttendanceStatus.HalfDay: halfDay++; break;
                case AttendanceStatus.Excused: excused++; break;
            }

            if (history.Count < 60)
            {
                history.Add(new StudentAttendanceHistoryItemDto(
                    entry.SessionId,
                    entry.Session.Date,
                    entry.Session.Period,
                    entry.Status.ToString(),
                    entry.Remarks));
            }
        }

        int total = entries.Count;
        double effectiveAttended = present + late + (halfDay * 0.5);
        double percentage = total > 0 ? Math.Round((effectiveAttended / total) * 100.0, 2) : 100.0;

        return new StudentAttendanceSummaryDto(
            studentId,
            total,
            present,
            absent,
            late,
            halfDay,
            excused,
            percentage,
            history);
    }

    public async Task<List<MissingAttendanceSectionDto>> GetMissingAttendanceSectionsAsync(Guid tenantId, DateOnly date, int? period = null, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Missing attendance sections lookup");

        var sessions = await _db.Sessions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId &&
                        s.Date == date &&
                        s.Period == period)
            .ToListAsync(cancellationToken);

        return sessions
            .Where(s => s.Status != AttendanceSessionStatus.Submitted)
            .Select(s => new MissingAttendanceSectionDto(
                s.SectionId,
                $"Section-{s.SectionId.ToString()[..6]}",
                "Class",
                s.TakenByStaffId,
                "Assigned Staff",
                s.Date,
                s.Period))
            .ToList();
    }

    public async Task<DailyAttendanceSummaryDto> GetDailyAttendanceSummaryAsync(Guid tenantId, DateOnly date, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Today attendance summary lookup");

        var sessions = await _db.Sessions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.Entries)
            .Where(s => s.TenantId == tenantId && s.Date == date)
            .ToListAsync(cancellationToken);

        var allEntries = sessions.SelectMany(s => s.Entries).ToList();
        var total = allEntries.Count;
        var present = allEntries.Count(e => e.Status == AttendanceStatus.Present || e.Status == AttendanceStatus.Late);
        var absent = allEntries.Count(e => e.Status == AttendanceStatus.Absent);

        double pct = total > 0 ? Math.Round(((double)present / total) * 100.0, 2) : 100.0;

        return new DailyAttendanceSummaryDto(total, present, absent, pct);
    }

    public async Task<List<DailyAttendanceTrendPointDto>> GetAttendanceTrendAsync(
        Guid tenantId,
        DateOnly endDate,
        int days = 6,
        CancellationToken cancellationToken = default)
    {
        var count = Math.Clamp(days, 1, 30);
        var windowStart = endDate.AddDays(-(count * 3 + 7));

        using var scope = _systemScope.Begin("Cross-module attendance trend lookup");

        var sessions = await _db.Sessions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.Entries)
            .Where(s => s.TenantId == tenantId && s.Date >= windowStart && s.Date <= endDate)
            .ToListAsync(cancellationToken);

        return sessions
            .GroupBy(s => s.Date)
            .Select(g =>
            {
                var entries = g.SelectMany(s => s.Entries).ToList();
                var total = entries.Count;
                var present = entries.Count(e => e.Status == AttendanceStatus.Present || e.Status == AttendanceStatus.Late);
                var pct = total > 0 ? Math.Round(((double)present / total) * 100.0, 1) : 0.0;
                return new DailyAttendanceTrendPointDto(
                    g.Key,
                    g.Key.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture),
                    total,
                    present,
                    pct);
            })
            .Where(p => p.TotalStudents > 0)
            .OrderByDescending(p => p.Date)
            .Take(count)
            .OrderBy(p => p.Date)
            .ToList();
    }

    public async Task<ClassAttendanceReportDto?> GetClassAttendanceReportAsync(Guid tenantId, Guid sectionId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Class attendance report lookup");

        var sessions = await _db.Sessions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.Entries)
            .Where(s => s.TenantId == tenantId &&
                        s.SectionId == sectionId &&
                        s.Date >= startDate &&
                        s.Date <= endDate &&
                        s.Status == AttendanceSessionStatus.Submitted)
            .ToListAsync(cancellationToken);

        var studentStats = new List<StudentAttendanceStatDto>();
        var studentGroups = sessions.SelectMany(s => s.Entries).GroupBy(e => e.StudentId);
        double totalPercentagesSum = 0;
        int studentCount = 0;

        foreach (var group in studentGroups)
        {
            studentCount++;
            var entries = group.ToList();
            int total = entries.Count;
            int present = entries.Count(e => e.Status == AttendanceStatus.Present);
            int absent = entries.Count(e => e.Status == AttendanceStatus.Absent);
            int late = entries.Count(e => e.Status == AttendanceStatus.Late);
            int halfDay = entries.Count(e => e.Status == AttendanceStatus.HalfDay);

            double effective = present + late + (halfDay * 0.5);
            double pct = total > 0 ? Math.Round((effective / total) * 100.0, 2) : 100.0;
            totalPercentagesSum += pct;

            studentStats.Add(new StudentAttendanceStatDto(
                group.Key,
                "ADM",
                $"Student-{group.Key.ToString()[..6]}",
                total,
                present,
                absent,
                late,
                halfDay,
                pct));
        }

        double classAvg = studentCount > 0 ? Math.Round(totalPercentagesSum / studentCount, 2) : 100.0;

        return new ClassAttendanceReportDto(
            sectionId,
            startDate,
            endDate,
            sessions.Count,
            classAvg,
            studentStats);
    }
}
