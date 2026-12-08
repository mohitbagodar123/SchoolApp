using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Attendance.Application.Common;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Entities;
using School.Attendance.Domain.Enums;
using School.Attendance.Domain.Services;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Attendance.Application.Commands;

public record StaffCheckInCommand(
    double Latitude,
    double Longitude,
    double? AccuracyMeters,
    bool IsMockLocation,
    bool IsOffline,
    DateTimeOffset? ClientTimestamp,
    Guid? OpId) : ICommand<StaffCheckInResponseDto>;

public class StaffCheckInCommandValidator : AbstractValidator<StaffCheckInCommand>
{
    public StaffCheckInCommandValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}

public class StaffCheckInCommandHandler : ICommandHandler<StaffCheckInCommand, StaffCheckInResponseDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory _userDirectory;
    private readonly IStaffDirectory _staffDirectory;
    private readonly ISchoolSettingsService _settingsService;
    private readonly ITenantService _tenantService;
    private readonly ILogger<StaffCheckInCommandHandler> _logger;

    public StaffCheckInCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory userDirectory,
        IStaffDirectory staffDirectory,
        ISchoolSettingsService settingsService,
        ITenantService tenantService,
        ILogger<StaffCheckInCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _staffDirectory = staffDirectory;
        _settingsService = settingsService;
        _tenantService = tenantService;
        _logger = logger;
    }

    public async Task<Result<StaffCheckInResponseDto>> HandleAsync(
        StaffCheckInCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<StaffCheckInResponseDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (command.IsMockLocation)
        {
            return Result<StaffCheckInResponseDto>.Failure(
                Error.Validation("MOCK_LOCATION_REJECTED", "Mock or spoofed GPS locations are not permitted for staff check-in."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staff = await StaffIdentityResolver.ResolveCurrentStaffAsync(tenantId, _currentUser, _userDirectory, _staffDirectory, cancellationToken);
        if (staff is null)
        {
            return Result<StaffCheckInResponseDto>.Failure(
                Error.NotFound("STAFF_NOT_FOUND", "No active staff profile is linked to the current user."));
        }

        // Idempotency check if OpId provided
        if (command.OpId.HasValue && command.OpId.Value != Guid.Empty)
        {
            var existingByOp = await _db.StaffAttendanceRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.OpId == command.OpId.Value, cancellationToken);

            if (existingByOp is not null)
            {
                var settings0 = await _settingsService.GetStaffAttendanceSettingsAsync(tenantId, cancellationToken);
                return Result<StaffCheckInResponseDto>.Success(new StaffCheckInResponseDto(
                    MapToDto(existingByOp, staff),
                    true,
                    existingByOp.CheckInDistanceMeters,
                    settings0.GeofenceRadiusMeters,
                    "Check-in already recorded."));
            }
        }

        var settings = await _settingsService.GetStaffAttendanceSettingsAsync(tenantId, cancellationToken);
        if (!settings.CampusLatitude.HasValue || !settings.CampusLongitude.HasValue)
        {
            return Result<StaffCheckInResponseDto>.Failure(
                Error.Validation("GEOFENCE_NOT_CONFIGURED", "School campus geofence coordinates are not configured yet. Please contact your administrator."));
        }

        var distanceMeters = GeofenceHelper.CalculateDistanceMeters(
            command.Latitude,
            command.Longitude,
            settings.CampusLatitude.Value,
            settings.CampusLongitude.Value);

        var isInside = distanceMeters <= settings.GeofenceRadiusMeters;
        if (!isInside)
        {
            return Result<StaffCheckInResponseDto>.Failure(
                Error.Validation(
                    "OUTSIDE_GEOFENCE",
                    $"You are {Math.Round(distanceMeters)} m from campus (allowed radius: {settings.GeofenceRadiusMeters} m). Submit an Override / On-Duty request if you are on official duty."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId, cancellationToken);
        var effectiveTime = command.IsOffline && command.ClientTimestamp.HasValue
            ? command.ClientTimestamp.Value
            : DateTimeOffset.UtcNow;

        var today = StaffAttendanceClassifier.GetSchoolLocalDate(effectiveTime, school?.TimeZone);

        var existingToday = await _db.StaffAttendanceRecords
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.StaffId == staff.Id && r.Date == today, cancellationToken);

        if (existingToday is not null)
        {
            return Result<StaffCheckInResponseDto>.Failure(
                Error.Conflict("ALREADY_CHECKED_IN", $"Attendance for {today:yyyy-MM-dd} is already recorded as {existingToday.Status}."));
        }

        var classifiedStatus = StaffAttendanceClassifier.ClassifyArrival(effectiveTime, settings, school?.TimeZone);
        var verificationStatus = command.IsOffline
            ? StaffVerificationStatus.PendingReview
            : StaffVerificationStatus.Verified;
        var finalStatus = command.IsOffline
            ? StaffAttendanceStatus.PendingVerification
            : classifiedStatus;

        var record = StaffAttendanceRecord.CreateCheckIn(
            tenantId,
            staff.Id,
            today,
            finalStatus,
            verificationStatus,
            effectiveTime,
            command.Latitude,
            command.Longitude,
            command.AccuracyMeters,
            distanceMeters,
            command.IsOffline,
            command.IsMockLocation,
            command.OpId,
            _currentUser.UserId);

        _db.StaffAttendanceRecords.Add(record);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Staff {StaffId} checked in for {Date} at {Distance}m (Offline={IsOffline}, Status={Status})",
            staff.Id, today, distanceMeters, command.IsOffline, record.Status);

        var message = command.IsOffline
            ? "Offline check-in synced and flagged for Principal verification."
            : $"Checked in as {record.Status} ({Math.Round(distanceMeters)} m from campus).";

        return Result<StaffCheckInResponseDto>.Success(new StaffCheckInResponseDto(
            MapToDto(record, staff),
            true,
            distanceMeters,
            settings.GeofenceRadiusMeters,
            message));
    }

    internal static StaffAttendanceRecordDto MapToDto(StaffAttendanceRecord r, School.Records.Contracts.DTOs.StaffDto staff) =>
        new(
            r.Id,
            r.StaffId,
            staff.FullName,
            staff.EmployeeCode,
            staff.Role,
            r.Date,
            r.Status.ToString(),
            r.VerificationStatus.ToString(),
            r.CheckInAt,
            r.CheckInDistanceMeters,
            r.IsCheckInOffline,
            r.CheckOutAt,
            r.CheckOutDistanceMeters,
            r.OverrideReason);
}

public record StaffCheckOutCommand(
    double Latitude,
    double Longitude,
    bool IsMockLocation) : ICommand<StaffAttendanceRecordDto>;

public class StaffCheckOutCommandHandler : ICommandHandler<StaffCheckOutCommand, StaffAttendanceRecordDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory _userDirectory;
    private readonly IStaffDirectory _staffDirectory;
    private readonly ISchoolSettingsService _settingsService;
    private readonly ITenantService _tenantService;

    public StaffCheckOutCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory userDirectory,
        IStaffDirectory staffDirectory,
        ISchoolSettingsService settingsService,
        ITenantService tenantService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _staffDirectory = staffDirectory;
        _settingsService = settingsService;
        _tenantService = tenantService;
    }

    public async Task<Result<StaffAttendanceRecordDto>> HandleAsync(
        StaffCheckOutCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (command.IsMockLocation)
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.Validation("MOCK_LOCATION_REJECTED", "Mock GPS locations are not permitted."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staff = await StaffIdentityResolver.ResolveCurrentStaffAsync(tenantId, _currentUser, _userDirectory, _staffDirectory, cancellationToken);
        if (staff is null)
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff profile not found."));
        }

        var settings = await _settingsService.GetStaffAttendanceSettingsAsync(tenantId, cancellationToken);
        if (!settings.CampusLatitude.HasValue || !settings.CampusLongitude.HasValue)
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.Validation("GEOFENCE_NOT_CONFIGURED", "Campus geofence is not configured."));
        }

        var distance = GeofenceHelper.CalculateDistanceMeters(
            command.Latitude, command.Longitude,
            settings.CampusLatitude.Value, settings.CampusLongitude.Value);

        if (distance > settings.GeofenceRadiusMeters)
        {
            return Result<StaffAttendanceRecordDto>.Failure(
                Error.Validation("OUTSIDE_GEOFENCE", $"Check-out must be within {settings.GeofenceRadiusMeters} m of campus (current: {Math.Round(distance)} m)."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId, cancellationToken);
        var today = StaffAttendanceClassifier.GetSchoolLocalDate(DateTimeOffset.UtcNow, school?.TimeZone);

        var record = await _db.StaffAttendanceRecords
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.StaffId == staff.Id && r.Date == today, cancellationToken);

        if (record is null)
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.NotFound("NOT_CHECKED_IN", "No check-in record found for today."));
        }

        record.RecordCheckOut(DateTimeOffset.UtcNow, command.Latitude, command.Longitude, distance);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<StaffAttendanceRecordDto>.Success(StaffCheckInCommandHandler.MapToDto(record, staff));
    }
}
