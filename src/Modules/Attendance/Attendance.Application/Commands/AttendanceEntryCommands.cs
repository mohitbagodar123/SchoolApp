using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Attendance.Application.Common;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Contracts.Events;
using School.Attendance.Domain.Entities;
using School.Attendance.Domain.Enums;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Attendance.Application.Commands;

public record UpdateAttendanceEntryCommand(
    Guid EntryId,
    string NewStatus,
    string? Remarks,
    string? Reason,
    Guid? OpId = null) : ICommand<AttendanceEntryDto>;

public class UpdateAttendanceEntryCommandValidator : AbstractValidator<UpdateAttendanceEntryCommand>
{
    public UpdateAttendanceEntryCommandValidator()
    {
        RuleFor(x => x.EntryId).NotEmpty();
        RuleFor(x => x.NewStatus).NotEmpty();
    }
}

public class UpdateAttendanceEntryCommandHandler : ICommandHandler<UpdateAttendanceEntryCommand, AttendanceEntryDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolSettingsService _settingsService;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<UpdateAttendanceEntryCommandHandler> _logger;
    private readonly ITenantService? _tenantService;

    public UpdateAttendanceEntryCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ISchoolSettingsService settingsService,
        IOutboxWriter outboxWriter,
        ILogger<UpdateAttendanceEntryCommandHandler> logger,
        ITenantService? tenantService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _settingsService = settingsService;
        _outboxWriter = outboxWriter;
        _logger = logger;
        _tenantService = tenantService;
    }

    public async Task<Result<AttendanceEntryDto>> HandleAsync(UpdateAttendanceEntryCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<AttendanceEntryDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var entry = await _db.Entries
            .Include(e => e.Session)
            .FirstOrDefaultAsync(e => e.Id == command.EntryId && e.TenantId == tenantId.Value, cancellationToken);

        if (entry == null)
        {
            return Result<AttendanceEntryDto>.Failure(Error.NotFound("ENTRY_NOT_FOUND", "Attendance entry not found."));
        }

        if (entry.Session.Status == AttendanceSessionStatus.Locked)
        {
            return Result<AttendanceEntryDto>.Failure(Error.Validation("ATTENDANCE_SESSION_LOCKED", "Session is locked."));
        }

        if (!Enum.TryParse<AttendanceStatus>(command.NewStatus, true, out var newStatus))
        {
            return Result<AttendanceEntryDto>.Failure(Error.Validation("INVALID_STATUS", $"Invalid attendance status: '{command.NewStatus}'."));
        }

        var userRole = _currentUser.Role ?? "Teacher";
        var userId = _currentUser.UserId ?? Guid.Empty;
        var isAdmin = string.Equals(userRole, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(userRole, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

        // Cut-off rule enforcement
        if (!isAdmin)
        {
            // Teacher edit check per ATT-008
            var settings = await _settingsService.GetSettingsAsync(tenantId.Value, cancellationToken);
            if (settings != null && settings.CutOffTime > TimeSpan.Zero)
            {
                var nowTime = await AttendanceCutOffHelper.GetLocalTimeOfDayAsync(_tenantService, tenantId.Value, DateTimeOffset.UtcNow, cancellationToken);
                if (nowTime > settings.CutOffTime)
                {
                    _logger.LogWarning("Teacher {UserId} attempted entry edit post cut-off", userId);
                    return Result<AttendanceEntryDto>.Failure(
                        Error.Validation("ATTENDANCE_CUTOFF_PASSED", $"Attendance edit cut-off time ({settings.CutOffTime:hh\\:mm}) has passed. Please submit an edit request."));
                }
            }
        }
        else
        {
            // School Admin edit reason enforcement per ATT-009: mandatory reason >= 5 chars
            if (string.IsNullOrWhiteSpace(command.Reason) || command.Reason.Trim().Length < 5)
            {
                return Result<AttendanceEntryDto>.Failure(
                    Error.Validation("REASON_REQUIRED", "Admin attendance edit requires a mandatory reason of at least 5 characters."));
            }
        }

        var oldStatus = entry.Status;
        var now = DateTimeOffset.UtcNow;
        var nextSyncSeq = await _db.NextSyncSeqAsync(cancellationToken);

        entry.UpdateStatus(newStatus, command.Remarks ?? entry.Remarks, now, nextSyncSeq, userId);

        // Audit entry per ATT-010
        var effectiveReason = !string.IsNullOrWhiteSpace(command.Reason)
            ? command.Reason.Trim()
            : $"Attendance status changed from {oldStatus} to {newStatus}";

        var audit = AttendanceAudit.Create(
            tenantId.Value,
            entry.Id,
            entry.SessionId,
            entry.StudentId,
            oldStatus.ToString(),
            newStatus.ToString(),
            userId,
            userRole,
            effectiveReason,
            command.OpId);
        await _db.Audits.AddAsync(audit, cancellationToken);

        // If previously Absent and now non-Absent, emit AbsenceCorrectedEvent per ATT-013
        if (oldStatus == AttendanceStatus.Absent && newStatus != AttendanceStatus.Absent)
        {
            var correctedEvent = new AbsenceCorrectedEvent(
                tenantId.Value,
                entry.SessionId,
                entry.Session.SectionId,
                entry.StudentId,
                entry.Session.Date,
                entry.Session.Period,
                oldStatus.ToString(),
                newStatus.ToString(),
                now);
            await _outboxWriter.EnqueueAsync(correctedEvent, tenantId.Value, "messaging", cancellationToken);
        }
        // If previously non-Absent and now Absent, emit AbsenceRecordedEvent per ATT-011
        else if (oldStatus != AttendanceStatus.Absent && newStatus == AttendanceStatus.Absent)
        {
            var absEvent = new AbsenceRecordedEvent(
                tenantId.Value,
                entry.SessionId,
                entry.Session.SectionId,
                entry.StudentId,
                entry.Session.Date,
                entry.Session.Period,
                now);
            await _outboxWriter.EnqueueAsync(absEvent, tenantId.Value, "messaging", cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);

        var dto = new AttendanceEntryDto(
            entry.Id,
            entry.SessionId,
            entry.StudentId,
            entry.Status.ToString(),
            entry.Remarks,
            entry.ClientMarkedAt,
            entry.SyncSeq);

        return Result<AttendanceEntryDto>.Success(dto);
    }
}
