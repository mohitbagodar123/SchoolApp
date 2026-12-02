using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;
using School.Tenancy.Domain.Entities;

namespace School.Tenancy.Application.Commands.Settings;

public record UpdateStaffAttendanceSettingsCommand(
    double? CampusLatitude,
    double? CampusLongitude,
    int GeofenceRadiusMeters,
    bool RequireStaffCheckOut,
    TimeSpan StaffCheckInTime,
    int GracePeriodMinutes,
    TimeSpan HalfDayCutOffTime,
    int LatesPerHalfDayDeduction,
    string PayrollDayBasis,
    List<DayOfWeek> WeeklyOffDays) : ICommand<StaffAttendanceSettingsDto>;

public class UpdateStaffAttendanceSettingsCommandValidator : AbstractValidator<UpdateStaffAttendanceSettingsCommand>
{
    public UpdateStaffAttendanceSettingsCommandValidator()
    {
        RuleFor(x => x.CampusLatitude)
            .InclusiveBetween(-90, 90)
            .When(x => x.CampusLatitude.HasValue);

        RuleFor(x => x.CampusLongitude)
            .InclusiveBetween(-180, 180)
            .When(x => x.CampusLongitude.HasValue);

        RuleFor(x => x)
            .Must(x => x.CampusLatitude.HasValue == x.CampusLongitude.HasValue)
            .WithMessage("Both campus latitude and longitude must be provided together.");

        RuleFor(x => x.GeofenceRadiusMeters).InclusiveBetween(20, 5000);
        RuleFor(x => x.GracePeriodMinutes).InclusiveBetween(0, 180);
        RuleFor(x => x.LatesPerHalfDayDeduction).InclusiveBetween(0, 31);
        RuleFor(x => x.PayrollDayBasis)
            .NotEmpty()
            .Must(b => b is "CalendarDays" or "Fixed30" or "WorkingDays")
            .WithMessage("PayrollDayBasis must be 'CalendarDays', 'Fixed30', or 'WorkingDays'.");
        RuleFor(x => x.WeeklyOffDays).NotNull();
    }
}

public class UpdateStaffAttendanceSettingsCommandHandler : ICommandHandler<UpdateStaffAttendanceSettingsCommand, StaffAttendanceSettingsDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<UpdateStaffAttendanceSettingsCommandHandler> _logger;

    public UpdateStaffAttendanceSettingsCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ILogger<UpdateStaffAttendanceSettingsCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<StaffAttendanceSettingsDto>> HandleAsync(
        UpdateStaffAttendanceSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StaffAttendanceSettingsDto>.Failure(
                Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var settings = await _db.SchoolSettings
            .FirstOrDefaultAsync(s => s.TenantId == currentTenantId, cancellationToken);

        if (settings is null)
        {
            settings = new SchoolSettings { TenantId = currentTenantId };
            _db.SchoolSettings.Add(settings);
        }

        settings.UpdateStaffAttendanceSettings(
            command.CampusLatitude,
            command.CampusLongitude,
            command.GeofenceRadiusMeters,
            command.RequireStaffCheckOut,
            command.StaffCheckInTime,
            command.GracePeriodMinutes,
            command.HalfDayCutOffTime,
            command.LatesPerHalfDayDeduction,
            command.PayrollDayBasis,
            command.WeeklyOffDays);

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Updated staff attendance & payroll settings for tenant {TenantId}. Radius: {Radius}m, Basis: {Basis}",
            currentTenantId, settings.GeofenceRadiusMeters, settings.PayrollDayBasis);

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
