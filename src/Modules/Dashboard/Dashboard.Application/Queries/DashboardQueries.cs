using Microsoft.EntityFrameworkCore;
using School.Academics.Contracts;
using School.Attendance.Contracts;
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
        var attendanceTask = _attendanceService.GetDailyAttendanceSummaryAsync(tid, targetDate, cancellationToken);
        var missingSectionsTask = _attendanceService.GetMissingAttendanceSectionsAsync(tid, targetDate, null, cancellationToken);
        var pendingMarksTask = _academicsService.GetPendingMarkSheetsSummaryAsync(tid, cancellationToken);
        var deliveryStatsTask = _messagingService.GetDailyDeliveryStatsAsync(tid, targetDate, cancellationToken);
        var studentCountTask = _studentDirectory.GetActiveStudentCountAsync(tid, cancellationToken);
        var teacherCountTask = _studentDirectory.GetActiveStaffCountAsync(tid, cancellationToken);

        await Task.WhenAll(attendanceTask, missingSectionsTask, pendingMarksTask, deliveryStatsTask, studentCountTask, teacherCountTask);

        var att = attendanceTask.Result;
        var missing = missingSectionsTask.Result;
        var marks = pendingMarksTask.Result;
        var delivery = deliveryStatsTask.Result;
        var totalStudents = studentCountTask.Result;
        var totalTeachers = teacherCountTask.Result;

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

    public GetPlatformOverviewQueryHandler(ITenantService tenantService)
    {
        _tenantService = tenantService;
    }

    public async Task<Result<PlatformOverviewDto>> HandleAsync(GetPlatformOverviewQuery query, CancellationToken cancellationToken = default)
    {
        var schools = await _tenantService.GetAllSchoolsAsync(cancellationToken);

        var totalSchools = schools.Count;
        var activeSchools = schools.Count(s => string.Equals(s.Status, "Active", StringComparison.OrdinalIgnoreCase));
        var suspendedSchools = schools.Count(s => string.Equals(s.Status, "Suspended", StringComparison.OrdinalIgnoreCase));
        var totalStudents = schools.Sum(s => s.MaxStudents);
        var totalSms = schools.Sum(s => s.SmsUsedThisMonth);

        var dto = new PlatformOverviewDto(
            totalSchools,
            activeSchools,
            suspendedSchools,
            totalStudents,
            totalSms);

        return Result<PlatformOverviewDto>.Success(dto);
    }
}

public record GetPlatformSchoolsQuery(int Page = 1, int PageSize = 50) : IQuery<List<PlatformSchoolSummaryDto>>;

public class GetPlatformSchoolsQueryHandler : IQueryHandler<GetPlatformSchoolsQuery, List<PlatformSchoolSummaryDto>>
{
    private readonly ITenantService _tenantService;

    public GetPlatformSchoolsQueryHandler(ITenantService tenantService)
    {
        _tenantService = tenantService;
    }

    public async Task<Result<List<PlatformSchoolSummaryDto>>> HandleAsync(GetPlatformSchoolsQuery query, CancellationToken cancellationToken = default)
    {
        var schools = await _tenantService.GetAllSchoolsAsync(cancellationToken);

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
                s.MaxStudents,
                0,
                s.SmsUsedThisMonth,
                s.SmsMonthlyCap,
                s.CreatedAt))
            .ToList();

        return Result<List<PlatformSchoolSummaryDto>>.Success(summaries);
    }
}
