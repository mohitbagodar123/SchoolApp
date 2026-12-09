using Microsoft.EntityFrameworkCore;
using School.Academics.Contracts;
using School.Attendance.Contracts;
using School.Attendance.Contracts.DTOs;
using School.Dashboard.Application.Common;
using School.Dashboard.Contracts.DTOs;
using School.Messaging.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Dashboard.Application.Queries;

public record GetSchoolAdminDashboardQuery(DateOnly? Date = null) : IQuery<SchoolAdminDashboardDto>;

public class GetSchoolAdminDashboardQueryHandler : IQueryHandler<GetSchoolAdminDashboardQuery, SchoolAdminDashboardDto>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IAttendanceService _attendanceService;
    private readonly IAcademicsService _academicsService;
    private readonly IMessagingService _messagingService;
    private readonly IStudentDirectory _studentDirectory;

    public GetSchoolAdminDashboardQueryHandler(
        IDashboardDbContext db,
        ITenantContext tenantContext,
        IAttendanceService attendanceService,
        IAcademicsService academicsService,
        IMessagingService messagingService,
        IStudentDirectory studentDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _attendanceService = attendanceService;
        _academicsService = academicsService;
        _messagingService = messagingService;
        _studentDirectory = studentDirectory;
    }

    public async Task<Result<SchoolAdminDashboardDto>> HandleAsync(GetSchoolAdminDashboardQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SchoolAdminDashboardDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var tid = tenantId.Value;
        var targetDate = query.Date ?? DateOnly.FromDateTime(DateTime.UtcNow);

        // Run aggregations across modules
        // Note: Query each module service sequentially or group by module to avoid concurrent DbContext execution on shared scoped instances
        var att = await _attendanceService.GetDailyAttendanceSummaryAsync(tid, targetDate, cancellationToken);
        var missing = await _attendanceService.GetMissingAttendanceSectionsAsync(tid, targetDate, null, cancellationToken);
        var marks = await _academicsService.GetPendingMarkSheetsSummaryAsync(tid, cancellationToken);
        var delivery = await _messagingService.GetDailyDeliveryStatsAsync(tid, targetDate, cancellationToken);
        var totalStudents = await _studentDirectory.GetActiveStudentCountAsync(tid, cancellationToken);
        var totalTeachers = await _studentDirectory.GetActiveStaffCountAsync(tid, cancellationToken);

        var dto = new SchoolAdminDashboardDto(
            new AttendanceSummaryDto(att.TotalStudents, att.PresentCount, att.AbsentCount, att.AttendancePercentage),
            missing,
            new MarkSheetsPendingDto(marks.DraftCount, marks.SubmittedCount, marks.ApprovedCount),
            new DeliverySummaryDto(delivery.TotalSent, delivery.Delivered, delivery.Failed, delivery.Unread),
            totalStudents,
            totalTeachers);

        return Result<SchoolAdminDashboardDto>.Success(dto);
    }
}

public record GetTeacherAssignmentsQuery(Guid? SectionId = null, Guid? TeacherUserId = null) : IQuery<List<TeacherAssignmentDto>>;

public class GetTeacherAssignmentsQueryHandler : IQueryHandler<GetTeacherAssignmentsQuery, List<TeacherAssignmentDto>>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetTeacherAssignmentsQueryHandler(IDashboardDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<TeacherAssignmentDto>>> HandleAsync(GetTeacherAssignmentsQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<TeacherAssignmentDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.TeacherAssignments
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId.Value);

        if (query.SectionId.HasValue)
        {
            dbQuery = dbQuery.Where(a => a.SectionId == query.SectionId.Value);
        }

        if (query.TeacherUserId.HasValue)
        {
            dbQuery = dbQuery.Where(a => a.TeacherUserId == query.TeacherUserId.Value);
        }

        var list = await dbQuery
            .OrderBy(a => a.SectionId)
            .Select(a => new TeacherAssignmentDto(
                a.Id,
                a.ClassRoomId,
                a.SectionId,
                a.SubjectId,
                a.TeacherUserId,
                a.IsClassTeacher))
            .ToListAsync(cancellationToken);

        return Result<List<TeacherAssignmentDto>>.Success(list);
    }
}

public record GetSubstituteGrantsQuery(Guid? SectionId = null, DateOnly? OnDate = null) : IQuery<List<SubstituteGrantDto>>;

public class GetSubstituteGrantsQueryHandler : IQueryHandler<GetSubstituteGrantsQuery, List<SubstituteGrantDto>>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetSubstituteGrantsQueryHandler(IDashboardDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<SubstituteGrantDto>>> HandleAsync(GetSubstituteGrantsQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<SubstituteGrantDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.SubstituteGrants
            .AsNoTracking()
            .Where(g => g.TenantId == tenantId.Value);

        if (query.SectionId.HasValue)
        {
            dbQuery = dbQuery.Where(g => g.SectionId == query.SectionId.Value);
        }

        if (query.OnDate.HasValue)
        {
            var date = query.OnDate.Value;
            dbQuery = dbQuery.Where(g => g.IsActive && g.StartDate <= date && g.EndDate >= date);
        }

        var list = await dbQuery
            .OrderByDescending(g => g.StartDate)
            .Select(g => new SubstituteGrantDto(
                g.Id,
                g.SectionId,
                g.SubstituteTeacherUserId,
                g.StartDate,
                g.EndDate,
                g.Reason,
                g.IsActive))
            .ToListAsync(cancellationToken);

        return Result<List<SubstituteGrantDto>>.Success(list);
    }
}

public record GetPlatformOverviewQuery : IQuery<PlatformOverviewDto>;

public class GetPlatformOverviewQueryHandler : IQueryHandler<GetPlatformOverviewQuery, PlatformOverviewDto>
{
    private readonly ITenantService _tenantService;
    private readonly IStudentDirectory _studentDirectory;

    public GetPlatformOverviewQueryHandler(ITenantService tenantService, IStudentDirectory studentDirectory)
    {
        _tenantService = tenantService;
        _studentDirectory = studentDirectory;
    }

    public async Task<Result<PlatformOverviewDto>> HandleAsync(GetPlatformOverviewQuery query, CancellationToken cancellationToken = default)
    {
        var schools = await _tenantService.GetAllSchoolsAsync(cancellationToken);
        var studentCounts = await _studentDirectory.GetActiveStudentCountsByTenantAsync(cancellationToken);

        var totalSchools = schools.Count;
        var activeSchools = schools.Count(s => string.Equals(s.Status, "Active", StringComparison.OrdinalIgnoreCase));
        var suspendedSchools = schools.Count(s => string.Equals(s.Status, "Suspended", StringComparison.OrdinalIgnoreCase));
        var totalStudents = schools.Sum(s => studentCounts.GetValueOrDefault(s.Id, 0));

        var dto = new PlatformOverviewDto(
            totalSchools,
            activeSchools,
            suspendedSchools,
            totalStudents);

        return Result<PlatformOverviewDto>.Success(dto);
    }
}

public record GetPlatformSchoolsQuery(int Page = 1, int PageSize = 50) : IQuery<List<PlatformSchoolSummaryDto>>;

public class GetPlatformSchoolsQueryHandler : IQueryHandler<GetPlatformSchoolsQuery, List<PlatformSchoolSummaryDto>>
{
    private readonly ITenantService _tenantService;
    private readonly IStudentDirectory _studentDirectory;

    public GetPlatformSchoolsQueryHandler(ITenantService tenantService, IStudentDirectory studentDirectory)
    {
        _tenantService = tenantService;
        _studentDirectory = studentDirectory;
    }

    public async Task<Result<List<PlatformSchoolSummaryDto>>> HandleAsync(GetPlatformSchoolsQuery query, CancellationToken cancellationToken = default)
    {
        var schools = await _tenantService.GetAllSchoolsAsync(cancellationToken);
        var studentCounts = await _studentDirectory.GetActiveStudentCountsByTenantAsync(cancellationToken);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var summaries = schools
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new PlatformSchoolSummaryDto(
                s.Id,
                s.Name,
                s.Code,
                s.Board,
                s.Status,
                studentCounts.GetValueOrDefault(s.Id, 0),
                0,
                s.CreatedAt,
                s.MaxStudents))
            .ToList();

        return Result<List<PlatformSchoolSummaryDto>>.Success(summaries);
    }
}

public record GetAttendanceTrendQuery(int Days = 6, DateOnly? EndDate = null) : IQuery<List<DailyAttendanceTrendPointDto>>;

public class GetAttendanceTrendQueryHandler : IQueryHandler<GetAttendanceTrendQuery, List<DailyAttendanceTrendPointDto>>
{
    private readonly ITenantContext _tenantContext;
    private readonly IAttendanceService _attendanceService;

    public GetAttendanceTrendQueryHandler(ITenantContext tenantContext, IAttendanceService attendanceService)
    {
        _tenantContext = tenantContext;
        _attendanceService = attendanceService;
    }

    public async Task<Result<List<DailyAttendanceTrendPointDto>>> HandleAsync(
        GetAttendanceTrendQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<DailyAttendanceTrendPointDto>>.Failure(
                Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var endDate = query.EndDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var points = await _attendanceService.GetAttendanceTrendAsync(
            tenantId.Value,
            endDate,
            query.Days,
            cancellationToken);

        return Result<List<DailyAttendanceTrendPointDto>>.Success(points);
    }
}
