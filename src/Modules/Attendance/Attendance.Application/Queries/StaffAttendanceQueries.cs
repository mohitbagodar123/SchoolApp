using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Common;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Enums;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Attendance.Application.Queries;

public record GetMyStaffAttendanceTodayQuery : IQuery<StaffAttendanceRecordDto?>;

public class GetMyStaffAttendanceTodayQueryHandler : IQueryHandler<GetMyStaffAttendanceTodayQuery, StaffAttendanceRecordDto?>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory _userDirectory;
    private readonly IStaffDirectory _staffDirectory;
    private readonly ITenantService _tenantService;

    public GetMyStaffAttendanceTodayQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory userDirectory,
        IStaffDirectory staffDirectory,
        ITenantService tenantService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _staffDirectory = staffDirectory;
        _tenantService = tenantService;
    }

    public async Task<Result<StaffAttendanceRecordDto?>> HandleAsync(
        GetMyStaffAttendanceTodayQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffAttendanceRecordDto?>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staff = await StaffIdentityResolver.ResolveCurrentStaffAsync(tenantId, _currentUser, _userDirectory, _staffDirectory, cancellationToken);
        if (staff is null)
        {
            return Result<StaffAttendanceRecordDto?>.Success(null);
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId, cancellationToken);
        var today = StaffAttendanceClassifier.GetSchoolLocalDate(DateTimeOffset.UtcNow, school?.TimeZone);

        var record = await _db.StaffAttendanceRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.StaffId == staff.Id && r.Date == today, cancellationToken);

        return Result<StaffAttendanceRecordDto?>.Success(
            record is null ? null : StaffCheckInCommandHandler.MapToDto(record, staff));
    }
}

public record GetMyStaffAttendanceHistoryQuery(int Year, int Month) : IQuery<List<StaffAttendanceRecordDto>>;

public class GetMyStaffAttendanceHistoryQueryHandler : IQueryHandler<GetMyStaffAttendanceHistoryQuery, List<StaffAttendanceRecordDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory _userDirectory;
    private readonly IStaffDirectory _staffDirectory;

    public GetMyStaffAttendanceHistoryQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory userDirectory,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<List<StaffAttendanceRecordDto>>> HandleAsync(
        GetMyStaffAttendanceHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<List<StaffAttendanceRecordDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staff = await StaffIdentityResolver.ResolveCurrentStaffAsync(tenantId, _currentUser, _userDirectory, _staffDirectory, cancellationToken);
        if (staff is null)
        {
            return Result<List<StaffAttendanceRecordDto>>.Success([]);
        }

        var start = new DateOnly(query.Year, query.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var records = await _db.StaffAttendanceRecords
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.StaffId == staff.Id && r.Date >= start && r.Date <= end)
            .OrderByDescending(r => r.Date)
            .ToListAsync(cancellationToken);

        return Result<List<StaffAttendanceRecordDto>>.Success(
            records.Select(r => StaffCheckInCommandHandler.MapToDto(r, staff)).ToList());
    }
}

public record GetDailyStaffPresenceBoardQuery(DateOnly Date) : IQuery<StaffPresenceBoardDto>;

public class GetDailyStaffPresenceBoardQueryHandler : IQueryHandler<GetDailyStaffPresenceBoardQuery, StaffPresenceBoardDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStaffDirectory _staffDirectory;

    public GetDailyStaffPresenceBoardQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<StaffPresenceBoardDto>> HandleAsync(
        GetDailyStaffPresenceBoardQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffPresenceBoardDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var allStaff = await _staffDirectory.GetActiveStaffAsync(tenantId, null, cancellationToken);
        var records = await _db.StaffAttendanceRecords
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.Date == query.Date)
            .ToDictionaryAsync(r => r.StaffId, cancellationToken);

        var items = new List<StaffPresenceBoardItemDto>();
        int present = 0, late = 0, halfDay = 0, onLeave = 0, absent = 0, pending = 0;

        foreach (var s in allStaff)
        {
            if (records.TryGetValue(s.Id, out var r))
            {
                switch (r.Status)
                {
                    case StaffAttendanceStatus.Present or StaffAttendanceStatus.OnDuty: present++; break;
                    case StaffAttendanceStatus.Late: late++; break;
                    case StaffAttendanceStatus.HalfDay: halfDay++; break;
                    case StaffAttendanceStatus.OnLeave: onLeave++; break;
                    case StaffAttendanceStatus.PendingVerification: pending++; break;
                    default: absent++; break;
                }

                items.Add(new StaffPresenceBoardItemDto(
                    s.Id, s.EmployeeCode, s.FullName, s.Role, s.Designation,
                    r.Status.ToString(), r.VerificationStatus.ToString(),
                    r.CheckInAt, r.CheckOutAt, r.CheckInDistanceMeters,
                    r.IsCheckInOffline, r.OverrideReason, s.PhotoUrl));
            }
            else
            {
                absent++;
                items.Add(new StaffPresenceBoardItemDto(
                    s.Id, s.EmployeeCode, s.FullName, s.Role, s.Designation,
                    "Absent", "None", null, null, null, false, null, s.PhotoUrl));
            }
        }

        return Result<StaffPresenceBoardDto>.Success(new StaffPresenceBoardDto(
            query.Date,
            allStaff.Count,
            present,
            late,
            halfDay,
            onLeave,
            absent,
            pending,
            items));
    }
}

public record GetStaffOverrideRequestsQuery(string? Status) : IQuery<List<StaffOverrideRequestDto>>;

public class GetStaffOverrideRequestsQueryHandler : IQueryHandler<GetStaffOverrideRequestsQuery, List<StaffOverrideRequestDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStaffDirectory _staffDirectory;

    public GetStaffOverrideRequestsQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<List<StaffOverrideRequestDto>>> HandleAsync(
        GetStaffOverrideRequestsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<List<StaffOverrideRequestDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var q = _db.StaffAttendanceOverrideRequests.AsNoTracking().Where(r => r.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<EditRequestStatus>(query.Status, true, out var st))
        {
            q = q.Where(r => r.Status == st);
        }

        var list = await q.OrderByDescending(r => r.CreatedAt).Take(200).ToListAsync(cancellationToken);
        var staffMap = (await _staffDirectory.GetActiveStaffAsync(tenantId, null, cancellationToken))
            .ToDictionary(s => s.Id);

        return Result<List<StaffOverrideRequestDto>>.Success(list.Select(r =>
        {
            staffMap.TryGetValue(r.StaffId, out var s);
            return new StaffOverrideRequestDto(
                r.Id, r.StaffId, s?.FullName ?? string.Empty, s?.EmployeeCode ?? string.Empty,
                r.Date, r.RequestType.ToString(), r.Reason,
                r.CapturedLat, r.CapturedLng, r.DistanceMeters,
                r.Status.ToString(), r.CreatedAt, r.DecisionNotes);
        }).ToList());
    }
}

public record GetStaffLeaveRequestsQuery(string? Status, bool OnlyMine) : IQuery<List<StaffLeaveRequestDto>>;

public class GetStaffLeaveRequestsQueryHandler : IQueryHandler<GetStaffLeaveRequestsQuery, List<StaffLeaveRequestDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory _userDirectory;
    private readonly IStaffDirectory _staffDirectory;

    public GetStaffLeaveRequestsQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory userDirectory,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<List<StaffLeaveRequestDto>>> HandleAsync(
        GetStaffLeaveRequestsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<List<StaffLeaveRequestDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var q = _db.StaffLeaveRequests.AsNoTracking().Where(l => l.TenantId == tenantId);

        if (query.OnlyMine)
        {
            var me = await StaffIdentityResolver.ResolveCurrentStaffAsync(tenantId, _currentUser, _userDirectory, _staffDirectory, cancellationToken);
            if (me is null)
            {
                return Result<List<StaffLeaveRequestDto>>.Success([]);
            }
            q = q.Where(l => l.StaffId == me.Id);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<LeaveStatus>(query.Status, true, out var st))
        {
            q = q.Where(l => l.Status == st);
        }

        var list = await q.OrderByDescending(l => l.CreatedAt).Take(200).ToListAsync(cancellationToken);
        var staffMap = (await _staffDirectory.GetActiveStaffAsync(tenantId, null, cancellationToken))
            .ToDictionary(s => s.Id);

        return Result<List<StaffLeaveRequestDto>>.Success(list.Select(l =>
        {
            staffMap.TryGetValue(l.StaffId, out var s);
            return new StaffLeaveRequestDto(
                l.Id, l.StaffId, s?.FullName ?? string.Empty, s?.EmployeeCode ?? string.Empty,
                l.StartDate, l.EndDate, l.LeaveType.ToString(), l.IsHalfDay,
                l.CalculateRequestedDays(), l.Reason, l.Status.ToString(),
                l.CreatedAt, l.DecisionNotes);
        }).ToList());
    }
}

public record GetSchoolHolidaysQuery(int Year) : IQuery<List<SchoolHolidayDto>>;

public class GetSchoolHolidaysQueryHandler : IQueryHandler<GetSchoolHolidaysQuery, List<SchoolHolidayDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetSchoolHolidaysQueryHandler(IAttendanceDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<SchoolHolidayDto>>> HandleAsync(
        GetSchoolHolidaysQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<List<SchoolHolidayDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var start = new DateOnly(query.Year, 1, 1);
        var end = new DateOnly(query.Year, 12, 31);

        var list = await _db.SchoolHolidays
            .AsNoTracking()
            .Where(h => h.TenantId == tenantId && h.Date >= start && h.Date <= end)
            .OrderBy(h => h.Date)
            .Select(h => new SchoolHolidayDto(h.Id, h.Date, h.Name, h.IsPaidHoliday))
            .ToListAsync(cancellationToken);

        return Result<List<SchoolHolidayDto>>.Success(list);
    }
}
