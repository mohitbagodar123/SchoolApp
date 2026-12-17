using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using School.Academics.Contracts;
using School.Attendance.Contracts;
using School.Attendance.Contracts.DTOs;
using School.Audit.Contracts;
using School.Dashboard.Application.Common;
using School.Dashboard.Contracts.DTOs;
using School.Identity.Contracts;
using School.Messaging.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;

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
    private readonly IUserDirectory? _userDirectory;
    private readonly IPlatformAuditReader? _auditReader;

    public GetPlatformOverviewQueryHandler(
        ITenantService tenantService,
        IStudentDirectory studentDirectory,
        IUserDirectory? userDirectory = null,
        IPlatformAuditReader? auditReader = null)
    {
        _tenantService = tenantService;
        _studentDirectory = studentDirectory;
        _userDirectory = userDirectory;
        _auditReader = auditReader;
    }

    public async Task<Result<PlatformOverviewDto>> HandleAsync(GetPlatformOverviewQuery query, CancellationToken cancellationToken = default)
    {
        var schools = await _tenantService.GetAllSchoolsAsync(cancellationToken);
        var studentCounts = await _studentDirectory.GetActiveStudentCountsByTenantAsync(cancellationToken);
        var userStats = _userDirectory is not null
            ? await _userDirectory.GetPlatformTenantUserStatsAsync(cancellationToken)
            : new Dictionary<Guid, PlatformTenantUserStatsDto>();
        var logins24h = _auditReader is not null
            ? await _auditReader.GetLoginCountSinceAsync(DateTimeOffset.UtcNow.AddHours(-24), cancellationToken)
            : 0;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var totalSchools = schools.Count;
        var activeSchools = schools.Count(s => string.Equals(s.Status, "Active", StringComparison.OrdinalIgnoreCase));
        var suspendedSchools = schools.Count(s => string.Equals(s.Status, "Suspended", StringComparison.OrdinalIgnoreCase));
        var totalStudents = schools.Sum(s => studentCounts.GetValueOrDefault(s.Id, 0));
        var paidSchools = schools.Count(s => string.Equals(s.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase));
        var overdueSchools = schools.Count(s => IsSchoolPaymentOverdue(s, today));
        var pendingSchools = schools.Count(s =>
            string.Equals(s.PaymentStatus, "Pending", StringComparison.OrdinalIgnoreCase) &&
            !IsSchoolPaymentOverdue(s, today));
        var activeUsers30d = userStats.Values.Sum(u => u.ActiveUsers30d);

        var dto = new PlatformOverviewDto(
            totalSchools,
            activeSchools,
            suspendedSchools,
            totalStudents,
            paidSchools,
            pendingSchools,
            overdueSchools,
            activeUsers30d,
            logins24h);

        return Result<PlatformOverviewDto>.Success(dto);
    }

    internal static bool IsSchoolPaymentOverdue(SchoolDto s, DateOnly today)
    {
        if (string.Equals(s.PaymentStatus, "Overdue", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(s.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s.PaymentStatus, "Waived", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return s.NextDueDate.HasValue && s.NextDueDate.Value < today;
    }
}

public record GetPlatformSchoolsQuery(int Page = 1, int PageSize = 50) : IQuery<List<PlatformSchoolSummaryDto>>;

public class GetPlatformSchoolsQueryHandler : IQueryHandler<GetPlatformSchoolsQuery, List<PlatformSchoolSummaryDto>>
{
    private readonly ITenantService _tenantService;
    private readonly IStudentDirectory _studentDirectory;
    private readonly IUserDirectory? _userDirectory;

    public GetPlatformSchoolsQueryHandler(
        ITenantService tenantService,
        IStudentDirectory studentDirectory,
        IUserDirectory? userDirectory = null)
    {
        _tenantService = tenantService;
        _studentDirectory = studentDirectory;
        _userDirectory = userDirectory;
    }

    public async Task<Result<List<PlatformSchoolSummaryDto>>> HandleAsync(GetPlatformSchoolsQuery query, CancellationToken cancellationToken = default)
    {
        var schools = await _tenantService.GetAllSchoolsAsync(cancellationToken);
        var studentCounts = await _studentDirectory.GetActiveStudentCountsByTenantAsync(cancellationToken);
        var userStats = _userDirectory is not null
            ? await _userDirectory.GetPlatformTenantUserStatsAsync(cancellationToken)
            : new Dictionary<Guid, PlatformTenantUserStatsDto>();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var summaries = schools
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s =>
            {
                userStats.TryGetValue(s.Id, out var stats);
                return new PlatformSchoolSummaryDto(
                    s.Id,
                    s.Name,
                    s.Code,
                    s.Board,
                    s.Status,
                    studentCounts.GetValueOrDefault(s.Id, 0),
                    stats?.ActiveUserCount ?? 0,
                    stats?.LastLoginAt,
                    s.MaxStudents,
                    stats?.StaffCount ?? 0,
                    stats?.ActiveUsers30d ?? 0,
                    s.SuspensionReason,
                    s.ContactEmail,
                    s.ContactMobile,
                    s.PaymentMode,
                    s.PaymentStatus,
                    s.SubscriptionPlan,
                    s.BillingCycle,
                    s.SubscriptionAmount,
                    s.LastPaymentDate,
                    s.NextDueDate,
                    s.PaymentReference,
                    s.BillingNotes,
                    GetPlatformOverviewQueryHandler.IsSchoolPaymentOverdue(s, today));
            })
            .ToList();

        return Result<List<PlatformSchoolSummaryDto>>.Success(summaries);
    }
}

public record GetSchoolPaymentsQuery(Guid SchoolId) : IQuery<List<SchoolPaymentDto>>;

public class GetSchoolPaymentsQueryHandler : IQueryHandler<GetSchoolPaymentsQuery, List<SchoolPaymentDto>>
{
    private readonly ITenantService _tenantService;

    public GetSchoolPaymentsQueryHandler(ITenantService tenantService)
    {
        _tenantService = tenantService;
    }

    public async Task<Result<List<SchoolPaymentDto>>> HandleAsync(GetSchoolPaymentsQuery query, CancellationToken cancellationToken = default)
    {
        var payments = await _tenantService.GetSchoolPaymentsAsync(query.SchoolId, cancellationToken);
        return Result<List<SchoolPaymentDto>>.Success(payments);
    }
}

public record GetPlatformLoginsQuery(
    Guid? SchoolId = null,
    string? Role = null,
    string? Action = null,
    int Page = 1,
    int PageSize = 50) : IQuery<List<PlatformLoginEventDto>>;

public class GetPlatformLoginsQueryHandler : IQueryHandler<GetPlatformLoginsQuery, List<PlatformLoginEventDto>>
{
    private readonly IPlatformAuditReader _auditReader;
    private readonly ITenantService _tenantService;
    private readonly IUserDirectory _userDirectory;

    public GetPlatformLoginsQueryHandler(
        IPlatformAuditReader auditReader,
        ITenantService tenantService,
        IUserDirectory userDirectory)
    {
        _auditReader = auditReader;
        _tenantService = tenantService;
        _userDirectory = userDirectory;
    }

    public async Task<Result<List<PlatformLoginEventDto>>> HandleAsync(GetPlatformLoginsQuery query, CancellationToken cancellationToken = default)
    {
        var entries = await _auditReader.GetRecentLoginEventsAsync(
            query.SchoolId,
            query.Role,
            query.Action,
            query.Page,
            query.PageSize,
            cancellationToken);

        var schools = await _tenantService.GetAllSchoolsAsync(cancellationToken);
        var schoolMap = schools.ToDictionary(s => s.Id);

        var userIds = entries
            .Where(e => e.ActorUserId.HasValue)
            .Select(e => e.ActorUserId!.Value)
            .Distinct()
            .ToList();
        var userLabels = await _userDirectory.GetUserDisplayLabelsAsync(userIds, cancellationToken);

        var result = entries.Select(e =>
        {
            schoolMap.TryGetValue(e.TenantId, out var school);
            var label = e.ActorUserId.HasValue && userLabels.TryGetValue(e.ActorUserId.Value, out var u)
                ? u.DisplayLabel
                : "Unknown";
            var (platform, deviceName, reason) = ParseLoginMetadata(e.AfterStateJson);

            return new PlatformLoginEventDto(
                e.Id,
                e.TenantId,
                school?.Name ?? (e.TenantId == Guid.Empty ? "Platform" : "Unknown School"),
                school?.Code ?? (e.TenantId == Guid.Empty ? "PLT" : string.Empty),
                e.ActorUserId,
                label,
                e.ActorRole,
                e.Action,
                platform,
                deviceName,
                reason,
                e.Timestamp);
        }).ToList();

        return Result<List<PlatformLoginEventDto>>.Success(result);
    }

    private static (string? Platform, string? DeviceName, string? Reason) ParseLoginMetadata(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return (null, null, null);
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string? platform = root.TryGetProperty("platform", out var p) ? p.GetString() : null;
            string? device = root.TryGetProperty("deviceName", out var d) ? d.GetString() : null;
            string? reason = root.TryGetProperty("reason", out var r) ? r.GetString() : null;
            return (platform, device, reason);
        }
        catch (JsonException)
        {
            return (null, null, null);
        }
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
