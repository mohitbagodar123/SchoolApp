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

public record SubmitAttendanceEntryItemDto(
    Guid StudentId,
    string Status,
    string? Remarks,
    DateTimeOffset? ClientMarkedAt);

public record SubmitAttendanceSessionCommand(
    Guid SessionId,
    List<SubmitAttendanceEntryItemDto> Entries,
    Guid? OpId = null) : ICommand<AttendanceSessionDto>;

public class SubmitAttendanceSessionCommandValidator : AbstractValidator<SubmitAttendanceSessionCommand>
{
    public SubmitAttendanceSessionCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty();
        RuleFor(x => x.Entries).NotNull();
    }
}

public class SubmitAttendanceSessionCommandHandler : ICommandHandler<SubmitAttendanceSessionCommand, AttendanceSessionDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolSettingsService _settingsService;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<SubmitAttendanceSessionCommandHandler> _logger;
    private readonly ITenantService? _tenantService;

    public SubmitAttendanceSessionCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ISchoolSettingsService settingsService,
        IOutboxWriter outboxWriter,
        ILogger<SubmitAttendanceSessionCommandHandler> logger,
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

    public async Task<Result<AttendanceSessionDto>> HandleAsync(SubmitAttendanceSessionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<AttendanceSessionDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var session = await _db.Sessions
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s => s.Id == command.SessionId && s.TenantId == tenantId.Value, cancellationToken);

        if (session == null)
        {
            return Result<AttendanceSessionDto>.Failure(Error.NotFound("SESSION_NOT_FOUND", "Attendance session not found."));
        }

        if (session.Status == AttendanceSessionStatus.Locked)
        {
            return Result<AttendanceSessionDto>.Failure(Error.Validation("ATTENDANCE_SESSION_LOCKED", "Session is locked and cannot be edited."));
        }

        var userRole = _currentUser.Role ?? "Teacher";
        var userId = _currentUser.UserId ?? Guid.Empty;

        // Cut-off enforcement for teachers per ATT-008
        if (!string.Equals(userRole, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(userRole, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
        {
            var settings = await _settingsService.GetSettingsAsync(tenantId.Value, cancellationToken);
            if (settings != null && settings.CutOffTime > TimeSpan.Zero)
            {
                var nowTime = await AttendanceCutOffHelper.GetLocalTimeOfDayAsync(_tenantService, tenantId.Value, DateTimeOffset.UtcNow, cancellationToken);
                if (nowTime > settings.CutOffTime)
                {
                    _logger.LogWarning("Teacher {UserId} attempted attendance submission after cut-off {CutOff}", userId, settings.CutOffTime);
                    return Result<AttendanceSessionDto>.Failure(
                        Error.Validation("ATTENDANCE_CUTOFF_PASSED", $"Attendance edit cut-off time ({settings.CutOffTime:hh\\:mm}) has passed."));
                }
            }
        }

        var now = DateTimeOffset.UtcNow;
        var existingEntries = session.Entries.ToDictionary(e => e.StudentId);
        var absenceEvents = new List<AbsenceRecordedEvent>();
        var nextSyncSeq = await _db.NextSyncSeqAsync(cancellationToken);

        // LV-003: Check approved leave requests covering session.Date to mark Leave and suppress absence alerts
        var approvedLeaveStudentIds = await _db.LeaveRequests
            .Where(l =>
                l.TenantId == tenantId.Value &&
                l.SectionId == session.SectionId &&
                l.Status == LeaveStatus.Approved &&
                l.StartDate <= session.Date &&
                l.EndDate >= session.Date)
            .Select(l => l.StudentId)
            .ToHashSetAsync(cancellationToken);

        int presentCount = 0;
        int absentCount = 0;
        int lateCount = 0;
        int halfDayCount = 0;

        foreach (var item in command.Entries)
        {
            if (!Enum.TryParse<AttendanceStatus>(item.Status, true, out var newStatus))
            {
                newStatus = AttendanceStatus.Present;
            }

            var hasApprovedLeave = approvedLeaveStudentIds.Contains(item.StudentId);
            if (hasApprovedLeave && newStatus == AttendanceStatus.Absent)
            {
                newStatus = AttendanceStatus.Excused;
            }

            var effectiveRemarks = hasApprovedLeave && newStatus == AttendanceStatus.Excused && string.IsNullOrWhiteSpace(item.Remarks)
                ? "Approved Leave"
                : item.Remarks;

            switch (newStatus)
            {
                case AttendanceStatus.Present:
                    presentCount++;
                    break;
                case AttendanceStatus.Absent:
                    absentCount++;
                    break;
                case AttendanceStatus.Late:
                    lateCount++;
                    break;
                case AttendanceStatus.HalfDay:
                    halfDayCount++;
                    break;
            }

            var markedAt = item.ClientMarkedAt ?? now;

            if (existingEntries.TryGetValue(item.StudentId, out var existing))
            {
                var oldStatusStr = existing.Status.ToString();
                if (existing.Status != newStatus || existing.Remarks != effectiveRemarks)
                {
                    existing.UpdateStatus(newStatus, effectiveRemarks, markedAt, nextSyncSeq, userId);

                    // Audit change
                    var audit = AttendanceAudit.Create(
                        tenantId.Value,
                        existing.Id,
                        session.Id,
                        item.StudentId,
                        oldStatusStr,
                        newStatus.ToString(),
                        userId,
                        userRole,
                        $"Attendance submission update: {oldStatusStr} -> {newStatus}",
                        command.OpId);
                    await _db.Audits.AddAsync(audit, cancellationToken);
                }
            }
            else
            {
                // New entry
                var entry = AttendanceEntry.Create(
                    tenantId.Value,
                    session.Id,
                    item.StudentId,
                    newStatus,
                    effectiveRemarks,
                    markedAt,
                    nextSyncSeq,
                    userId);

                session.AddEntry(entry);
                await _db.Entries.AddAsync(entry, cancellationToken);

                // Initial audit
                var audit = AttendanceAudit.Create(
                    tenantId.Value,
                    entry.Id,
                    session.Id,
                    item.StudentId,
                    null,
                    newStatus.ToString(),
                    userId,
                    userRole,
                    $"Initial attendance mark: {newStatus}",
                    command.OpId);
                await _db.Audits.AddAsync(audit, cancellationToken);
            }

            // If absent, emit AbsenceRecordedEvent in the same transaction per ATT-011
            if (newStatus == AttendanceStatus.Absent)
            {
                absenceEvents.Add(new AbsenceRecordedEvent(
                    tenantId.Value,
                    session.Id,
                    session.SectionId,
                    item.StudentId,
                    session.Date,
                    session.Period,
                    now));
            }
        }

        session.Submit(userId, now);

        // Enqueue absence events in transactional outbox
        foreach (var absEvent in absenceEvents)
        {
            await _outboxWriter.EnqueueAsync(absEvent, tenantId.Value, "messaging", cancellationToken);
        }

        // Enqueue session submitted event
        var submittedEvent = new AttendanceSubmittedEvent(
            tenantId.Value,
            session.Id,
            session.SectionId,
            session.Date,
            session.Period,
            userId,
            command.Entries.Count,
            presentCount,
            absentCount,
            lateCount,
            halfDayCount,
            now);
        await _outboxWriter.EnqueueAsync(submittedEvent, tenantId.Value, "default", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        var dto = new AttendanceSessionDto(
            session.Id,
            session.AcademicYearId,
            session.SectionId,
            session.Date,
            session.Period,
            session.TakenByStaffId,
            session.Status.ToString(),
            session.SubmittedAt,
            session.SubmittedByUserId,
            session.Entries.Select(e => new AttendanceEntryDto(
                e.Id,
                e.SessionId,
                e.StudentId,
                e.Status.ToString(),
                e.Remarks,
                e.ClientMarkedAt,
                e.SyncSeq)).ToList());

        return Result<AttendanceSessionDto>.Success(dto);
    }
}
