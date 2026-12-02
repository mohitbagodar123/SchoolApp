using Microsoft.EntityFrameworkCore;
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

public record SubmitStaffOverrideRequestCommand(
    DateOnly Date,
    string RequestType,
    string Reason,
    double? Latitude,
    double? Longitude) : ICommand<StaffOverrideRequestDto>;

public class SubmitStaffOverrideRequestCommandHandler : ICommandHandler<SubmitStaffOverrideRequestCommand, StaffOverrideRequestDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory _userDirectory;
    private readonly IStaffDirectory _staffDirectory;
    private readonly ISchoolSettingsService _settingsService;

    public SubmitStaffOverrideRequestCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory userDirectory,
        IStaffDirectory staffDirectory,
        ISchoolSettingsService settingsService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _staffDirectory = staffDirectory;
        _settingsService = settingsService;
    }

    public async Task<Result<StaffOverrideRequestDto>> HandleAsync(
        SubmitStaffOverrideRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffOverrideRequestDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (string.IsNullOrWhiteSpace(command.Reason))
        {
            return Result<StaffOverrideRequestDto>.Failure(Error.Validation("REASON_REQUIRED", "Reason is required."));
        }

        if (!Enum.TryParse<StaffOverrideRequestType>(command.RequestType, true, out var reqType))
        {
            return Result<StaffOverrideRequestDto>.Failure(Error.Validation("INVALID_REQUEST_TYPE", "Invalid override request type."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staff = await StaffIdentityResolver.ResolveCurrentStaffAsync(tenantId, _currentUser, _userDirectory, _staffDirectory, cancellationToken);
        if (staff is null)
        {
            return Result<StaffOverrideRequestDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff profile not found."));
        }

        double? distance = null;
        if (command.Latitude.HasValue && command.Longitude.HasValue)
        {
            var settings = await _settingsService.GetStaffAttendanceSettingsAsync(tenantId, cancellationToken);
            if (settings.CampusLatitude.HasValue && settings.CampusLongitude.HasValue)
            {
                distance = GeofenceHelper.CalculateDistanceMeters(
                    command.Latitude.Value, command.Longitude.Value,
                    settings.CampusLatitude.Value, settings.CampusLongitude.Value);
            }
        }

        var req = StaffAttendanceOverrideRequest.Create(
            tenantId,
            staff.Id,
            command.Date,
            reqType,
            command.Reason,
            command.Latitude,
            command.Longitude,
            distance,
            _currentUser.UserId ?? Guid.Empty);

        _db.StaffAttendanceOverrideRequests.Add(req);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<StaffOverrideRequestDto>.Success(MapOverrideToDto(req, staff.FullName, staff.EmployeeCode));
    }

    internal static StaffOverrideRequestDto MapOverrideToDto(
        StaffAttendanceOverrideRequest req,
        string fullName,
        string employeeCode) =>
        new(
            req.Id,
            req.StaffId,
            fullName,
            employeeCode,
            req.Date,
            req.RequestType.ToString(),
            req.Reason,
            req.CapturedLat,
            req.CapturedLng,
            req.DistanceMeters,
            req.Status.ToString(),
            req.CreatedAt,
            req.DecisionNotes);
}

public record DecideStaffOverrideRequestCommand(
    Guid RequestId,
    bool Approve,
    string? ApprovedStatus,
    string? Notes) : ICommand<StaffOverrideRequestDto>;

public class DecideStaffOverrideRequestCommandHandler : ICommandHandler<DecideStaffOverrideRequestCommand, StaffOverrideRequestDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffDirectory _staffDirectory;

    public DecideStaffOverrideRequestCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<StaffOverrideRequestDto>> HandleAsync(
        DecideStaffOverrideRequestCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffOverrideRequestDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var req = await _db.StaffAttendanceOverrideRequests
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == command.RequestId, cancellationToken);

        if (req is null)
        {
            return Result<StaffOverrideRequestDto>.Failure(Error.NotFound("OVERRIDE_NOT_FOUND", "Override request not found."));
        }

        if (req.Status != EditRequestStatus.Pending)
        {
            return Result<StaffOverrideRequestDto>.Failure(Error.Conflict("ALREADY_DECIDED", "Override request is already decided."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        if (command.Approve)
        {
            var finalStatus = StaffAttendanceStatus.Present;
            if (!string.IsNullOrWhiteSpace(command.ApprovedStatus) &&
                Enum.TryParse<StaffAttendanceStatus>(command.ApprovedStatus, true, out var parsed))
            {
                finalStatus = parsed;
            }
            else if (req.RequestType == StaffOverrideRequestType.OnDuty)
            {
                finalStatus = StaffAttendanceStatus.OnDuty;
            }

            req.Approve(userId, command.Notes);

            var existing = await _db.StaffAttendanceRecords
                .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.StaffId == req.StaffId && r.Date == req.Date, cancellationToken);

            StaffAttendanceRecord targetRecord;
            string? oldStatus = existing?.Status.ToString();
            if (existing is null)
            {
                targetRecord = StaffAttendanceRecord.CreateManualOrLeave(
                    tenantId, req.StaffId, req.Date, finalStatus, $"Override approved: {req.Reason}", userId);
                _db.StaffAttendanceRecords.Add(targetRecord);
            }
            else
            {
                existing.Approve(finalStatus, userId, command.Notes ?? req.Reason);
                targetRecord = existing;
            }

            _db.Audits.Add(AttendanceAudit.Create(
                tenantId, targetRecord.Id, Guid.Empty, req.StaffId, oldStatus, finalStatus.ToString(),
                userId, _currentUser.Role ?? "Principal",
                $"Staff override approved ({req.StaffId} on {req.Date}): {req.Reason}"));
        }
        else
        {
            req.Reject(userId, command.Notes);
        }

        await _db.SaveChangesAsync(cancellationToken);

        var staff = await _staffDirectory.GetByIdAsync(tenantId, req.StaffId, cancellationToken);
        return Result<StaffOverrideRequestDto>.Success(
            SubmitStaffOverrideRequestCommandHandler.MapOverrideToDto(
                req,
                staff?.FullName ?? string.Empty,
                staff?.EmployeeCode ?? string.Empty));
    }
}

public record ManualMarkStaffAttendanceCommand(
    Guid StaffId,
    DateOnly Date,
    string Status,
    string Reason) : ICommand<StaffAttendanceRecordDto>;

public class ManualMarkStaffAttendanceCommandHandler : ICommandHandler<ManualMarkStaffAttendanceCommand, StaffAttendanceRecordDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffDirectory _staffDirectory;

    public ManualMarkStaffAttendanceCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<StaffAttendanceRecordDto>> HandleAsync(
        ManualMarkStaffAttendanceCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (string.IsNullOrWhiteSpace(command.Reason))
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.Validation("REASON_REQUIRED", "Audit reason is required for manual staff attendance."));
        }

        if (!Enum.TryParse<StaffAttendanceStatus>(command.Status, true, out var status))
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.Validation("INVALID_STATUS", "Invalid staff attendance status."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staff = await _staffDirectory.GetByIdAsync(tenantId, command.StaffId, cancellationToken);
        if (staff is null)
        {
            return Result<StaffAttendanceRecordDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff member not found."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        var record = await _db.StaffAttendanceRecords
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.StaffId == command.StaffId && r.Date == command.Date, cancellationToken);

        string? previousStatus = record?.Status.ToString();
        if (record is null)
        {
            record = StaffAttendanceRecord.CreateManualOrLeave(
                tenantId, command.StaffId, command.Date, status, command.Reason, userId);
            _db.StaffAttendanceRecords.Add(record);
        }
        else
        {
            record.UpdateStatusManually(status, command.Reason, userId);
        }

        _db.Audits.Add(AttendanceAudit.Create(
            tenantId, record.Id, Guid.Empty, command.StaffId, previousStatus, status.ToString(),
            userId, _currentUser.Role ?? "Principal",
            $"Manual staff attendance ({staff.EmployeeCode} on {command.Date}): {command.Reason}"));

        await _db.SaveChangesAsync(cancellationToken);

        return Result<StaffAttendanceRecordDto>.Success(StaffCheckInCommandHandler.MapToDto(record, staff));
    }
}
