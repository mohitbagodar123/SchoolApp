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
}
