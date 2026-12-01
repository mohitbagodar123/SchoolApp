using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Attendance.Application.Common;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Entities;
using School.Attendance.Domain.Enums;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Attendance.Application.Queries;

public record GetOrCreateAttendanceSessionQuery(
    Guid SectionId,
    DateOnly Date,
    int? Period = null,
    Guid? AcademicYearId = null) : IQuery<AttendanceSessionDto>;

public class GetOrCreateAttendanceSessionQueryHandler : IQueryHandler<GetOrCreateAttendanceSessionQuery, AttendanceSessionDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ILogger<GetOrCreateAttendanceSessionQueryHandler> _logger;

    public GetOrCreateAttendanceSessionQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory,
        ILogger<GetOrCreateAttendanceSessionQueryHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
        _logger = logger;
    }

    public async Task<Result<AttendanceSessionDto>> HandleAsync(GetOrCreateAttendanceSessionQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<AttendanceSessionDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        // ATT-001: Check if session exists for (tenant, section, date, period)
        var session = await _db.Sessions
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s =>
                s.TenantId == tenantId.Value &&
                s.SectionId == query.SectionId &&
                s.Date == query.Date &&
                s.Period == query.Period,
                cancellationToken);

        if (session != null)
        {
            var existingDto = MapSessionToDto(session);
            return Result<AttendanceSessionDto>.Success(existingDto);
        }

        // If not found, fetch roster for the section
        var students = await _studentDirectory.GetStudentsBySectionAsync(tenantId.Value, query.SectionId, cancellationToken);

        var userId = _currentUser.UserId ?? Guid.Empty;
        var academicYearId = query.AcademicYearId ?? Guid.Empty;

        // Create new session in Draft state
        var newSession = AttendanceSession.Create(
            tenantId.Value,
            academicYearId,
            query.SectionId,
            query.Date,
            query.Period,
            userId,
            userId);

        var nextSeq = await _db.NextSyncSeqAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;

        // LV-003: Pre-populate students with approved leave as Leave instead of Present
        var approvedLeaveStudentIds = await _db.LeaveRequests
            .Where(l =>
                l.TenantId == tenantId.Value &&
                l.SectionId == query.SectionId &&
                l.Status == LeaveStatus.Approved &&
                l.StartDate <= query.Date &&
                l.EndDate >= query.Date)
            .Select(l => l.StudentId)
            .ToHashSetAsync(cancellationToken);

        // ATT-002: Default all students in roster to Present (or Approved Leave per LV-003)
        foreach (var student in students)
        {
            var hasApprovedLeave = approvedLeaveStudentIds.Contains(student.Id);
            var entry = AttendanceEntry.Create(
                tenantId.Value,
                newSession.Id,
                student.Id,
                hasApprovedLeave ? AttendanceStatus.Excused : AttendanceStatus.Present,
                hasApprovedLeave ? "Approved Leave" : null,
                now,
                nextSeq,
                userId);
            newSession.AddEntry(entry);
            await _db.Entries.AddAsync(entry, cancellationToken);
        }

        await _db.Sessions.AddAsync(newSession, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = MapSessionToDto(newSession);
        return Result<AttendanceSessionDto>.Success(dto);
    }

    private static AttendanceSessionDto MapSessionToDto(AttendanceSession session)
    {
        return new AttendanceSessionDto(
            session.Id,
            session.AcademicYearId,
            session.SectionId,
            session.Date,
            session.Period,
            session.TakenByStaffId,
            session.Status.ToString(),
            session.SubmittedAt,
            session.SubmittedByUserId,
            session.Entries.Select(e => new AttendanceEntryDto(
                e.Id,
                e.SessionId,
                e.StudentId,
                e.Status.ToString(),
                e.Remarks,
                e.ClientMarkedAt,
                e.SyncSeq)).ToList());
    }
}

public record GetStudentAttendanceHistoryQuery(Guid StudentId) : IQuery<StudentAttendanceSummaryDto>;

public class GetStudentAttendanceHistoryQueryHandler : IQueryHandler<GetStudentAttendanceHistoryQuery, StudentAttendanceSummaryDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetStudentAttendanceHistoryQueryHandler(
        IAttendanceDbContext db,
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

    public async Task<Result<StudentAttendanceSummaryDto>> HandleAsync(GetStudentAttendanceHistoryQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StudentAttendanceSummaryDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (_currentUser is { IsAuthenticated: true } &&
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
            if (!linked.Any(s => s.StudentId == query.StudentId))
            {
                return Result<StudentAttendanceSummaryDto>.Failure(Error.Forbidden("ACCESS_DENIED", "You can only view attendance history for your own linked children."));
            }
        }

        var entries = await _db.Entries
            .Include(e => e.Session)
            .Where(e => e.StudentId == query.StudentId && e.TenantId == tenantId.Value)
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

        var summary = new StudentAttendanceSummaryDto(
            query.StudentId,
            total,
            present,
            absent,
            late,
            halfDay,
            excused,
            percentage,
            history);

        return Result<StudentAttendanceSummaryDto>.Success(summary);
    }
}

public record GetClassAttendanceReportQuery(
    Guid SectionId,
    DateOnly StartDate,
    DateOnly EndDate) : IQuery<ClassAttendanceReportDto>;

public class GetClassAttendanceReportQueryHandler : IQueryHandler<GetClassAttendanceReportQuery, ClassAttendanceReportDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStudentDirectory _studentDirectory;

    public GetClassAttendanceReportQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        IStudentDirectory studentDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _studentDirectory = studentDirectory;
    }

    public async Task<Result<ClassAttendanceReportDto>> HandleAsync(GetClassAttendanceReportQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ClassAttendanceReportDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var sessions = await _db.Sessions
            .Include(s => s.Entries)
            .Where(s => s.TenantId == tenantId.Value &&
                        s.SectionId == query.SectionId &&
                        s.Date >= query.StartDate &&
                        s.Date <= query.EndDate &&
                        s.Status == AttendanceSessionStatus.Submitted)
            .ToListAsync(cancellationToken);

        var students = await _studentDirectory.GetStudentsBySectionAsync(tenantId.Value, query.SectionId, cancellationToken);
        var studentStats = new List<StudentAttendanceStatDto>();

        double totalPercentagesSum = 0;

        foreach (var student in students)
        {
            var studentEntries = sessions.SelectMany(s => s.Entries).Where(e => e.StudentId == student.Id).ToList();
            int total = studentEntries.Count;
            int present = studentEntries.Count(e => e.Status == AttendanceStatus.Present);
            int absent = studentEntries.Count(e => e.Status == AttendanceStatus.Absent);
            int late = studentEntries.Count(e => e.Status == AttendanceStatus.Late);
            int halfDay = studentEntries.Count(e => e.Status == AttendanceStatus.HalfDay);

            double effective = present + late + (halfDay * 0.5);
            double pct = total > 0 ? Math.Round((effective / total) * 100.0, 2) : 100.0;
            totalPercentagesSum += pct;

            studentStats.Add(new StudentAttendanceStatDto(
                student.Id,
                student.AdmissionNumber,
                student.FullName,
                total,
                present,
                absent,
                late,
                halfDay,
                pct));
        }

        double classAvg = students.Count > 0 ? Math.Round(totalPercentagesSum / students.Count, 2) : 100.0;

        var report = new ClassAttendanceReportDto(
            query.SectionId,
            query.StartDate,
            query.EndDate,
            sessions.Count,
            classAvg,
            studentStats);

        return Result<ClassAttendanceReportDto>.Success(report);
    }
}

public record GetDefaultersReportQuery(
    Guid? SectionId = null,
    double Threshold = 75.0) : IQuery<List<DefaulterStudentDto>>;

public class GetDefaultersReportQueryHandler : IQueryHandler<GetDefaultersReportQuery, List<DefaulterStudentDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStudentDirectory _studentDirectory;

    public GetDefaultersReportQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        IStudentDirectory studentDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _studentDirectory = studentDirectory;
    }

    public async Task<Result<List<DefaulterStudentDto>>> HandleAsync(GetDefaultersReportQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<DefaulterStudentDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var sessionsQuery = _db.Sessions
            .Include(s => s.Entries)
            .Where(s => s.TenantId == tenantId.Value && s.Status == AttendanceSessionStatus.Submitted);

        if (query.SectionId.HasValue && query.SectionId.Value != Guid.Empty)
        {
            sessionsQuery = sessionsQuery.Where(s => s.SectionId == query.SectionId.Value);
        }

        var sessions = await sessionsQuery.ToListAsync(cancellationToken);
        var entriesByStudent = sessions.SelectMany(s => s.Entries)
            .GroupBy(e => e.StudentId)
            .ToList();

        var defaulters = new List<DefaulterStudentDto>();

        foreach (var group in entriesByStudent)
        {
            var studentId = group.Key;
            int total = group.Count();
            if (total == 0) continue;

            int present = group.Count(e => e.Status == AttendanceStatus.Present);
            int late = group.Count(e => e.Status == AttendanceStatus.Late);
            int halfDay = group.Count(e => e.Status == AttendanceStatus.HalfDay);

            double attended = present + late + (halfDay * 0.5);
            double percentage = Math.Round((attended / total) * 100.0, 2);

            // Defaulter: strictly below threshold (default 75% per ATT-015)
            if (percentage < query.Threshold)
            {
                var student = await _studentDirectory.GetStudentByIdAsync(tenantId.Value, studentId, cancellationToken);
                defaulters.Add(new DefaulterStudentDto(
                    studentId,
                    student?.AdmissionNumber ?? "UNKNOWN",
                    student?.FullName ?? "Unknown Student",
                    student?.SectionId ?? Guid.Empty,
                    student?.SectionId.ToString() ?? "Section",
                    total,
                    (int)Math.Round(attended),
                    percentage));
            }
        }

        return Result<List<DefaulterStudentDto>>.Success(defaulters);
    }
}

public record GetMissingAttendanceReportQuery(
    DateOnly Date,
    int? Period = null) : IQuery<List<MissingAttendanceSectionDto>>;

public class GetMissingAttendanceReportQueryHandler : IQueryHandler<GetMissingAttendanceReportQuery, List<MissingAttendanceSectionDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetMissingAttendanceReportQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<MissingAttendanceSectionDto>>> HandleAsync(GetMissingAttendanceReportQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<MissingAttendanceSectionDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        // Sessions submitted for the date
        var submittedSectionIds = await _db.Sessions
            .Where(s => s.TenantId == tenantId.Value &&
                        s.Date == query.Date &&
                        s.Period == query.Period &&
                        s.Status == AttendanceSessionStatus.Submitted)
            .Select(s => s.SectionId)
            .Distinct()
            .ToListAsync(cancellationToken);

        // Sections that have draft sessions or missing sessions
        var allSessions = await _db.Sessions
            .Where(s => s.TenantId == tenantId.Value &&
                        s.Date == query.Date &&
                        s.Period == query.Period)
            .ToListAsync(cancellationToken);

        var missing = allSessions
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

        return Result<List<MissingAttendanceSectionDto>>.Success(missing);
    }
}

public record GetAttendanceEditRequestsQuery(string? Status = null) : IQuery<List<AttendanceEditRequestDto>>;

public class GetAttendanceEditRequestsQueryHandler : IQueryHandler<GetAttendanceEditRequestsQuery, List<AttendanceEditRequestDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetAttendanceEditRequestsQueryHandler(IAttendanceDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<AttendanceEditRequestDto>>> HandleAsync(GetAttendanceEditRequestsQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<AttendanceEditRequestDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.EditRequests.Where(r => r.TenantId == tenantId.Value);

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<EditRequestStatus>(query.Status, true, out var status))
        {
            dbQuery = dbQuery.Where(r => r.Status == status);
        }

        var list = await dbQuery
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new AttendanceEditRequestDto(
                r.Id,
                r.SessionId,
                r.EntryId,
                r.StudentId,
                r.ProposedStatus.ToString(),
                r.Reason,
                r.Status.ToString(),
                r.RequestedByUserId,
                r.DecidedByUserId,
                r.DecidedAt,
                r.DecisionNotes,
                r.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<List<AttendanceEditRequestDto>>.Success(list);
    }
}

public record SyncPullQuery(
    string Scope,
    long Cursor,
    int Limit = 50) : IQuery<SyncPullResponseDto<AttendanceEntryDto>>;

public class SyncPullQueryHandler : IQueryHandler<SyncPullQuery, SyncPullResponseDto<AttendanceEntryDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;

    public SyncPullQueryHandler(IAttendanceDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<SyncPullResponseDto<AttendanceEntryDto>>> HandleAsync(SyncPullQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SyncPullResponseDto<AttendanceEntryDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var limit = Math.Clamp(query.Limit, 1, 500);
        var entries = await _db.Entries
            .Where(e => e.TenantId == tenantId.Value && e.SyncSeq > query.Cursor)
            .OrderBy(e => e.SyncSeq)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);

        var hasMore = entries.Count > limit;
        var items = entries.Take(limit).Select(e => new AttendanceEntryDto(
            e.Id,
            e.SessionId,
            e.StudentId,
            e.Status.ToString(),
            e.Remarks,
            e.ClientMarkedAt,
            e.SyncSeq)).ToList();

        var nextCursor = items.Count > 0 ? items.Max(i => i.SyncSeq) : query.Cursor;

        var response = new SyncPullResponseDto<AttendanceEntryDto>(
            query.Scope,
            query.Cursor,
            nextCursor,
            hasMore,
            false,
            DateTimeOffset.UtcNow,
            items);

        return Result<SyncPullResponseDto<AttendanceEntryDto>>.Success(response);
    }
}
