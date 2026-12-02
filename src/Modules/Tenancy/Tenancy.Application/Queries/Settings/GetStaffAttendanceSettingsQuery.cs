using Microsoft.EntityFrameworkCore;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Application.Queries.Settings;

public record GetStaffAttendanceSettingsQuery : IQuery<StaffAttendanceSettingsDto>;

public class GetStaffAttendanceSettingsQueryHandler : IQueryHandler<GetStaffAttendanceSettingsQuery, StaffAttendanceSettingsDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetStaffAttendanceSettingsQueryHandler(ITenancyDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<StaffAttendanceSettingsDto>> HandleAsync(
        GetStaffAttendanceSettingsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StaffAttendanceSettingsDto>.Failure(
                Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var settings = await _db.SchoolSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == currentTenantId, cancellationToken);

        if (settings is null)
        {
            return Result<StaffAttendanceSettingsDto>.Success(new StaffAttendanceSettingsDto(
                currentTenantId,
                null,
                null,
                150,
                false,
                new TimeSpan(8, 30, 0),
                15,
                new TimeSpan(11, 0, 0),
                3,
                "CalendarDays",
                [DayOfWeek.Sunday]));
        }

        return Result<StaffAttendanceSettingsDto>.Success(new StaffAttendanceSettingsDto(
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
            settings.WeeklyOffDays));
    }
}
