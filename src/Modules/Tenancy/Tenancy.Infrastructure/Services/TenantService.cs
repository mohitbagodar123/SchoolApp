using Microsoft.EntityFrameworkCore;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;
using SchoolEntity = School.Tenancy.Domain.Entities.School;

namespace School.Tenancy.Infrastructure.Services;

public class TenantService : ITenantService
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;

    public TenantService(ITenancyDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Check if tenant is active");

        var school = await _db.Schools
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == tenantId, cancellationToken);

        return school is not null && school.IsActive;
    }

    public async Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get school metadata by tenant ID");

        var school = await _db.Schools
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == tenantId, cancellationToken);

        if (school is null)
        {
            return null;
        }

        return new SchoolDto(
            school.Id,
            school.Name,
            school.Code,
            school.Board,
            school.TimeZone,
            school.Languages,
            school.Status,
            school.SuspensionReason,
            school.MaxStudents,
            school.SmsMonthlyCap,
            school.SmsUsedThisMonth,
            school.ContactEmail,
            school.ContactMobile,
            school.CreatedAt);
    }

    public async Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get all schools across platform");

        var schools = await _db.Schools
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);

        return schools.Select(s => new SchoolDto(
            s.Id,
            s.Name,
            s.Code,
            s.Board,
            s.TimeZone,
            s.Languages,
            s.Status,
            s.SuspensionReason,
            s.MaxStudents,
            s.SmsMonthlyCap,
            s.SmsUsedThisMonth,
            s.ContactEmail,
            s.ContactMobile,
            s.CreatedAt)).ToList();
    }

    public async Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, int? smsMonthlyCap, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Update school limits via system scope");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, cancellationToken);
        if (school is null) return false;

        var targetMax = maxStudents ?? school.MaxStudents;
        var targetSms = smsMonthlyCap ?? school.SmsMonthlyCap;
        school.UpdateLimits(targetMax, targetSms);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Suspend school via system scope");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, cancellationToken);
        if (school is null) return false;

        school.Suspend(reason);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Reactivate school via system scope");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, cancellationToken);
        if (school is null) return false;

        school.Reactivate();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public class SchoolSettingsService : ISchoolSettingsService
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;

    public SchoolSettingsService(ITenancyDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<SchoolSettingsDto?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get school settings by tenant ID");

        var settings = await _db.SchoolSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings is null)
        {
            return new SchoolSettingsDto(
                tenantId,
                "Daily",
                new TimeSpan(11, 0, 0),
                "Percentage",
                true,
                ["en", "hi"]);
        }

        return new SchoolSettingsDto(
            settings.TenantId,
            settings.AttendanceMode,
            settings.CutOffTime,
            settings.GradingScheme,
            settings.SmsFallbackEnabled,
            settings.SupportedLanguages);
    }

    public async Task<StaffAttendanceSettingsDto> GetStaffAttendanceSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Get staff attendance settings by tenant ID");

        var settings = await _db.SchoolSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (settings is null)
        {
            return new StaffAttendanceSettingsDto(
                tenantId,
                null,
                null,
                150,
                false,
                new TimeSpan(8, 30, 0),
                15,
                new TimeSpan(11, 0, 0),
                3,
                "CalendarDays",
                [DayOfWeek.Sunday]);
        }

        return new StaffAttendanceSettingsDto(
            settings.TenantId,
            settings.CampusLatitude,
            settings.CampusLongitude,
            settings.GeofenceRadiusMeters,
            settings.RequireStaffCheckOut,
            settings.StaffCheckInTime,
            settings.GracePeriodMinutes,
            settings.HalfDayCutOffTime,
            settings.LatesPerHalfDayDeduction,
            settings.PayrollDayBasis,
            settings.WeeklyOffDays);
    }
}
