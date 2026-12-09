using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.Academics.Domain.Entities;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Queries.Timetable;

public record GetSectionTimetableQuery(Guid SectionId) : IQuery<List<TimetableSlotDto>>;

public class GetSectionTimetableQueryHandler : IQueryHandler<GetSectionTimetableQuery, List<TimetableSlotDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetSectionTimetableQueryHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<TimetableSlotDto>>> HandleAsync(GetSectionTimetableQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<TimetableSlotDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var periodTimes = await TimetableScheduleQueryHelper.GetActivePeriodTimesAsync(_db, tenantId.Value, cancellationToken);

        var rawSlots = await _db.TimetableSlots
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value && s.SectionId == query.SectionId)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.PeriodNumber)
            .ToListAsync(cancellationToken);

        var slots = rawSlots
            .Select(s =>
            {
                var (start, end) = periodTimes.TryGetValue(s.PeriodNumber, out var times)
                    ? times
                    : (s.StartTime, s.EndTime);
                return new TimetableSlotDto(
                    s.Id,
                    s.AcademicYearId,
                    s.ClassRoomId,
                    s.SectionId,
                    s.DayOfWeek,
                    s.PeriodNumber,
                    start,
                    end,
                    s.SubjectId,
                    s.SubjectName,
                    s.SubjectCode,
                    s.TeacherStaffId,
                    s.TeacherName,
                    s.RoomNumber);
            })
            .ToList();

        return Result<List<TimetableSlotDto>>.Success(slots);
    }
}

public record GetTeacherScheduleQuery(Guid StaffId, DayOfWeek? DayOfWeek = null) : IQuery<List<TimetableSlotDto>>;

public class GetTeacherScheduleQueryHandler : IQueryHandler<GetTeacherScheduleQuery, List<TimetableSlotDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetTeacherScheduleQueryHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<TimetableSlotDto>>> HandleAsync(GetTeacherScheduleQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<TimetableSlotDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.TimetableSlots
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value && s.TeacherStaffId == query.StaffId);

        if (query.DayOfWeek.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.DayOfWeek == query.DayOfWeek.Value);
        }

        var periodTimes = await TimetableScheduleQueryHelper.GetActivePeriodTimesAsync(_db, tenantId.Value, cancellationToken);

        var rawSlots = await dbQuery
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.PeriodNumber)
            .ToListAsync(cancellationToken);

        var slots = rawSlots
            .Select(s =>
            {
                var (start, end) = periodTimes.TryGetValue(s.PeriodNumber, out var times)
                    ? times
                    : (s.StartTime, s.EndTime);
                return new TimetableSlotDto(
                    s.Id,
                    s.AcademicYearId,
                    s.ClassRoomId,
                    s.SectionId,
                    s.DayOfWeek,
                    s.PeriodNumber,
                    start,
                    end,
                    s.SubjectId,
                    s.SubjectName,
                    s.SubjectCode,
                    s.TeacherStaffId,
                    s.TeacherName,
                    s.RoomNumber);
            })
            .ToList();

        return Result<List<TimetableSlotDto>>.Success(slots);
    }
}

public record GetSubstitutionsQuery(
    DateOnly? Date = null,
    Guid? SectionId = null,
    Guid? StaffId = null) : IQuery<List<TeacherSubstitutionDto>>;

public class GetSubstitutionsQueryHandler : IQueryHandler<GetSubstitutionsQuery, List<TeacherSubstitutionDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetSubstitutionsQueryHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<TeacherSubstitutionDto>>> HandleAsync(GetSubstitutionsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<TeacherSubstitutionDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.TeacherSubstitutions
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value);

        if (query.Date.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.Date == query.Date.Value);
        }

        if (query.SectionId.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.SectionId == query.SectionId.Value);
        }

        if (query.StaffId.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.OriginalTeacherStaffId == query.StaffId.Value || s.SubstituteTeacherStaffId == query.StaffId.Value);
        }

        var list = await dbQuery
            .OrderByDescending(s => s.Date)
            .ThenBy(s => s.PeriodNumber)
            .Select(s => new TeacherSubstitutionDto(
                s.Id,
                s.Date,
                s.TimetableSlotId,
                s.SectionId,
                s.PeriodNumber,
                s.SubjectName,
                s.OriginalTeacherStaffId,
                s.OriginalTeacherName,
                s.SubstituteTeacherStaffId,
                s.SubstituteTeacherName,
                s.Reason,
                s.Status,
                s.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<List<TeacherSubstitutionDto>>.Success(list);
    }
}

public record GetAvailableSubstitutesQuery(
    DateOnly Date,
    int PeriodNumber,
    Guid SectionId) : IQuery<List<AvailableSubstituteTeacherDto>>;

public class GetAvailableSubstitutesQueryHandler : IQueryHandler<GetAvailableSubstitutesQuery, List<AvailableSubstituteTeacherDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStaffDirectory _staffDirectory;

    public GetAvailableSubstitutesQueryHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<List<AvailableSubstituteTeacherDto>>> HandleAsync(GetAvailableSubstitutesQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<AvailableSubstituteTeacherDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        // Get day of week for the given date
        var dayOfWeek = query.Date.DayOfWeek;

        // 1. Get all active teachers
        var allTeachers = await _staffDirectory.GetActiveStaffAsync(tenantId.Value, "Teacher", cancellationToken);

        // 2. Find which teachers are teaching in PeriodNumber on this DayOfWeek
        var busyTeacherIdsFromTimetable = await _db.TimetableSlots
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value && s.DayOfWeek == dayOfWeek && s.PeriodNumber == query.PeriodNumber)
            .Select(s => s.TeacherStaffId)
            .Distinct()
            .ToListAsync(cancellationToken);

        // 3. Find which teachers are already assigned as substitutes in this PeriodNumber on this Date
        var busyTeacherIdsFromSubstitutions = await _db.TeacherSubstitutions
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value && s.Date == query.Date && s.PeriodNumber == query.PeriodNumber && s.Status == "Assigned")
            .Select(s => s.SubstituteTeacherStaffId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var allBusyIds = busyTeacherIdsFromTimetable.Concat(busyTeacherIdsFromSubstitutions).ToHashSet();

        // 4. Calculate total periods taught today by each teacher
        var periodsTaughtToday = await _db.TimetableSlots
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value && s.DayOfWeek == dayOfWeek)
            .GroupBy(s => s.TeacherStaffId)
            .Select(g => new { TeacherStaffId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TeacherStaffId, x => x.Count, cancellationToken);

        var result = allTeachers.Select(t =>
        {
            var isFree = !allBusyIds.Contains(t.Id);
            var periods = periodsTaughtToday.TryGetValue(t.Id, out var count) ? count : 0;

            return new AvailableSubstituteTeacherDto(
                t.Id,
                t.EmployeeCode,
                t.FullName,
                t.Designation ?? t.Role,
                t.Mobile,
                periods,
                isFree);
        })
        .OrderByDescending(t => t.IsFree)
        .ThenBy(t => t.TotalPeriodsToday)
        .ThenBy(t => t.FullName)
        .ToList();

        return Result<List<AvailableSubstituteTeacherDto>>.Success(result);
    }
}

public record GetTimetableSchedulesQuery : IQuery<List<TimetableScheduleProfileDto>>;

public class GetTimetableSchedulesQueryHandler : IQueryHandler<GetTimetableSchedulesQuery, List<TimetableScheduleProfileDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetTimetableSchedulesQueryHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<TimetableScheduleProfileDto>>> HandleAsync(GetTimetableSchedulesQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<TimetableScheduleProfileDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var profiles = await _db.TimetableScheduleProfiles
            .Include(p => p.Periods)
            .Where(p => p.TenantId == tenantId.Value)
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);

        if (profiles.Count == 0)
        {
            profiles = TimetableScheduleProfile.CreateDefaultProfiles(tenantId.Value, DateTimeOffset.UtcNow);
            _db.TimetableScheduleProfiles.AddRange(profiles);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var dtos = profiles.Select(TimetableScheduleQueryHelper.MapToDto).ToList();
        return Result<List<TimetableScheduleProfileDto>>.Success(dtos);
    }
}

internal static class TimetableScheduleQueryHelper
{
    public static async Task<Dictionary<int, (string StartTime, string EndTime)>> GetActivePeriodTimesAsync(
        IAcademicsDbContext db,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var active = await db.TimetableScheduleProfiles
            .AsNoTracking()
            .Include(p => p.Periods)
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.IsActive, cancellationToken);

        if (active == null)
        {
            return new Dictionary<int, (string StartTime, string EndTime)>();
        }

        return active.Periods
            .GroupBy(p => p.PeriodNumber)
            .ToDictionary(g => g.Key, g => (g.First().StartTime, g.First().EndTime));
    }

    public static TimetableScheduleProfileDto MapToDto(TimetableScheduleProfile profile)
    {
        var days = profile.WorkingDays
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var d) ? d : 0)
            .Where(d => d is >= 1 and <= 7)
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        var periods = profile.Periods
            .OrderBy(p => p.PeriodNumber)
            .Select(p => new TimetablePeriodConfigDto(
                p.PeriodNumber,
                p.Label,
                p.StartTime,
                p.EndTime,
                p.BreakAfterLabel,
                p.BreakAfterStartTime,
                p.BreakAfterEndTime,
                p.IsLunchBreak))
            .ToList();

        return new TimetableScheduleProfileDto(
            profile.Id,
            profile.Name,
            profile.SessionType,
            profile.IsActive,
            days,
            periods);
    }
}
