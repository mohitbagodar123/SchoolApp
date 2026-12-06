using System.Text.Json;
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

public record SyncPushCommand(
    Guid? ClientId,
    string? ClientVersion,
    List<SyncPushOperationDto> Operations) : ICommand<SyncPushResponseDto>;

public class SyncPushCommandValidator : AbstractValidator<SyncPushCommand>
{
    public SyncPushCommandValidator()
    {
        RuleFor(x => x.Operations).NotNull().WithMessage("Operations list must not be null.");
        RuleFor(x => x.Operations.Count).LessThanOrEqualTo(100).WithMessage("Maximum batch size is 100 operations.");
    }
}

public class SyncPushCommandHandler : ICommandHandler<SyncPushCommand, SyncPushResponseDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolSettingsService _settingsService;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<SyncPushCommandHandler> _logger;
    private readonly ITenantService? _tenantService;

    public SyncPushCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ISchoolSettingsService settingsService,
        IOutboxWriter outboxWriter,
        ILogger<SyncPushCommandHandler> logger,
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

    public async Task<Result<SyncPushResponseDto>> HandleAsync(SyncPushCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SyncPushResponseDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var results = new List<SyncPushItemResultDto>();
        var serverTime = DateTimeOffset.UtcNow;
        var userRole = _currentUser.Role ?? "Teacher";
        var userId = _currentUser.UserId ?? Guid.Empty;
        var isAdmin = string.Equals(userRole, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(userRole, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

        // Pre-fetch school settings for cut-off checks in school local timezone
        var settings = await _settingsService.GetSettingsAsync(tenantId.Value, cancellationToken);
        var cutOffPassed = false;
        if (!isAdmin && settings != null && settings.CutOffTime > TimeSpan.Zero)
        {
            var localTime = await AttendanceCutOffHelper.GetLocalTimeOfDayAsync(_tenantService, tenantId.Value, serverTime, cancellationToken);
            cutOffPassed = localTime > settings.CutOffTime;
        }

        foreach (var op in command.Operations)
        {
            // ATT-006: Idempotent check
            var existingOp = await _db.ProcessedSyncOps.FirstOrDefaultAsync(
                p => p.OpId == op.OpId && p.TenantId == tenantId.Value,
                cancellationToken);

            if (existingOp != null)
            {
                var existingStatus = existingOp.Status switch
                {
                    SyncOpStatus.Applied => "duplicate",
                    SyncOpStatus.Duplicate => "duplicate",
                    SyncOpStatus.Conflict => "conflict",
                    _ => "rejected"
                };
                results.Add(new SyncPushItemResultDto(
                    op.OpId,
                    existingStatus,
                    existingOp.ServerSyncSeq,
                    existingStatus == "duplicate" ? null : $"PREVIOUS_{existingStatus.ToUpperInvariant()}",
                    existingStatus == "duplicate" ? null : existingOp.ResultJson,
                    null));
                continue;
            }

            // Clamp client timestamp to server receive time +/- 24 hours per ATT-007
            var clampedTimestamp = ClampTimestamp(op.ClientTimestamp, serverTime);

            try
            {
                var itemResult = await ProcessSingleOpAsync(
                    tenantId.Value,
                    op,
                    clampedTimestamp,
                    serverTime,
                    userRole,
                    userId,
                    isAdmin,
                    cutOffPassed,
                    settings?.CutOffTime,
                    cancellationToken);

                results.Add(itemResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing sync op {OpId}", op.OpId);
                var processed = ProcessedSyncOp.Create(
                    tenantId.Value,
                    op.OpId,
                    op.EntityType,
                    op.Action,
                    SyncOpStatus.Rejected,
                    op.ClientTimestamp,
                    "Operation processing error");
                await _db.ProcessedSyncOps.AddAsync(processed, cancellationToken);

                results.Add(new SyncPushItemResultDto(
                    op.OpId,
                    "rejected",
                    null,
                    "PROCESSING_ERROR",
                    "Failed to process sync operation payload.",
                    null));
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        var response = new SyncPushResponseDto(
            Guid.CreateVersion7(),
            serverTime,
            results);

        return Result<SyncPushResponseDto>.Success(response);
    }

    private async Task<SyncPushItemResultDto> ProcessSingleOpAsync(
        Guid tenantId,
        SyncPushOperationDto op,
        DateTimeOffset clampedTimestamp,
        DateTimeOffset serverTime,
        string userRole,
        Guid userId,
        bool isAdmin,
        bool cutOffPassed,
        TimeSpan? cutOffTime,
        CancellationToken cancellationToken)
    {
        if (string.Equals(op.EntityType, "attendance_entry", StringComparison.OrdinalIgnoreCase))
        {
            return await ProcessAttendanceEntryOpAsync(
                tenantId,
                op,
                clampedTimestamp,
                serverTime,
                userRole,
                userId,
                isAdmin,
                cutOffPassed,
                cutOffTime,
                cancellationToken);
        }
        else if (string.Equals(op.EntityType, "attendance_session", StringComparison.OrdinalIgnoreCase))
        {
            return await ProcessAttendanceSessionOpAsync(
                tenantId,
                op,
                clampedTimestamp,
                serverTime,
                userRole,
                userId,
                isAdmin,
                cutOffPassed,
                cutOffTime,
                cancellationToken);
        }

        var rej = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Rejected, op.ClientTimestamp, "Unknown entity type");
        await _db.ProcessedSyncOps.AddAsync(rej, cancellationToken);

        return new SyncPushItemResultDto(op.OpId, "rejected", null, "UNKNOWN_ENTITY", $"Unknown entity type: '{op.EntityType}'.", null);
    }

    private async Task<SyncPushItemResultDto> ProcessAttendanceEntryOpAsync(
        Guid tenantId,
        SyncPushOperationDto op,
        DateTimeOffset clampedTimestamp,
        DateTimeOffset serverTime,
        string userRole,
        Guid userId,
        bool isAdmin,
        bool cutOffPassed,
        TimeSpan? cutOffTime,
        CancellationToken cancellationToken)
    {
        // Check cut-off per ATT-008
        if (!isAdmin && cutOffPassed)
        {
            var cutOffMsg = $"Attendance cut-off passed ({cutOffTime:hh\\:mm}).";
            var rej = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Rejected, op.ClientTimestamp, cutOffMsg);
            await _db.ProcessedSyncOps.AddAsync(rej, cancellationToken);
            return new SyncPushItemResultDto(op.OpId, "rejected", null, "ATTENDANCE_CUTOFF_PASSED", cutOffMsg, null);
        }

        var entryId = op.Payload.TryGetProperty("entryId", out var eIdProp) && eIdProp.TryGetGuid(out var parsedEntryId)
            ? parsedEntryId
            : Guid.Empty;
        var statusStr = op.Payload.TryGetProperty("status", out var sProp) ? sProp.GetString() : "Present";
        var remarks = op.Payload.TryGetProperty("remarks", out var rProp) ? rProp.GetString() : null;
        var reason = op.Payload.TryGetProperty("reason", out var reaProp) ? reaProp.GetString() : null;

        if (!Enum.TryParse<AttendanceStatus>(statusStr, true, out var newStatus))
        {
            newStatus = AttendanceStatus.Present;
        }

        if (isAdmin && (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5))
        {
            var rej = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Rejected, op.ClientTimestamp, "Reason required");
            await _db.ProcessedSyncOps.AddAsync(rej, cancellationToken);
            return new SyncPushItemResultDto(op.OpId, "rejected", null, "REASON_REQUIRED", "Admin edits require a reason of at least 5 characters.", null);
        }

        var entry = await _db.Entries
            .Include(e => e.Session)
            .FirstOrDefaultAsync(e => e.Id == entryId && e.TenantId == tenantId, cancellationToken);

        if (entry == null)
        {
            var rej = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Rejected, op.ClientTimestamp, "Entry not found");
            await _db.ProcessedSyncOps.AddAsync(rej, cancellationToken);
            return new SyncPushItemResultDto(op.OpId, "rejected", null, "ENTRY_NOT_FOUND", "Attendance entry not found.", null);
        }

        if (entry.Session.Status == AttendanceSessionStatus.Locked)
        {
            var rej = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Rejected, op.ClientTimestamp, "Session locked");
            await _db.ProcessedSyncOps.AddAsync(rej, cancellationToken);
            return new SyncPushItemResultDto(op.OpId, "rejected", null, "ATTENDANCE_SESSION_LOCKED", "Session is locked and cannot be edited.", null);
        }

        // Conflict check per ATT-007
        // Check latest audit actor: if last audit was by Admin and current user is Teacher, Admin takes precedence
        var lastAudit = await _db.Audits
            .Where(a => a.EntryId == entryId && a.TenantId == tenantId)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastAudit != null && !isAdmin && string.Equals(lastAudit.ChangedByRole, "SchoolAdmin", StringComparison.OrdinalIgnoreCase))
        {
            // Teacher change preempted by Admin
            var conflictState = new { entry.Status, entry.Remarks, entry.ClientMarkedAt, OverriddenBy = lastAudit.ChangedByRole };
            var conf = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Conflict, op.ClientTimestamp, "Admin precedence");
            await _db.ProcessedSyncOps.AddAsync(conf, cancellationToken);

            return new SyncPushItemResultDto(op.OpId, "conflict", null, "CONFLICT_PREEMPTED", "Admin edit overrides teacher edit.", conflictState);
        }

        // If both are teachers, check clamped timestamp
        if (lastAudit != null && !isAdmin && !string.Equals(lastAudit.ChangedByRole, "SchoolAdmin", StringComparison.OrdinalIgnoreCase))
        {
            if (entry.ClientMarkedAt > clampedTimestamp)
            {
                var conflictState = new { entry.Status, entry.Remarks, entry.ClientMarkedAt };
                var conf = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Conflict, op.ClientTimestamp, "Timestamp conflict");
                await _db.ProcessedSyncOps.AddAsync(conf, cancellationToken);

                return new SyncPushItemResultDto(op.OpId, "conflict", null, "CONFLICT_OUTDATED", "Server has a newer edit from another teacher.", conflictState);
            }
        }

        var oldStatus = entry.Status;
        var nextSeq = await _db.NextSyncSeqAsync(cancellationToken);
        entry.UpdateStatus(newStatus, remarks, clampedTimestamp, nextSeq, userId);

        var auditReason = !string.IsNullOrWhiteSpace(reason) ? reason : $"Sync update {oldStatus} -> {newStatus}";
        var audit = AttendanceAudit.Create(
            tenantId,
            entry.Id,
            entry.SessionId,
            entry.StudentId,
            oldStatus.ToString(),
            newStatus.ToString(),
            userId,
            userRole,
            auditReason,
            op.OpId);
        await _db.Audits.AddAsync(audit, cancellationToken);

        if (oldStatus == AttendanceStatus.Absent && newStatus != AttendanceStatus.Absent)
        {
            var correctedEvent = new AbsenceCorrectedEvent(
                tenantId,
                entry.SessionId,
                entry.Session.SectionId,
                entry.StudentId,
                entry.Session.Date,
                entry.Session.Period,
                oldStatus.ToString(),
                newStatus.ToString(),
                serverTime);
            await _outboxWriter.EnqueueAsync(correctedEvent, tenantId, "messaging", cancellationToken);
        }
        else if (oldStatus != AttendanceStatus.Absent && newStatus == AttendanceStatus.Absent)
        {
            var absEvent = new AbsenceRecordedEvent(
                tenantId,
                entry.SessionId,
                entry.Session.SectionId,
                entry.StudentId,
                entry.Session.Date,
                entry.Session.Period,
                serverTime);
            await _outboxWriter.EnqueueAsync(absEvent, tenantId, "messaging", cancellationToken);
        }

        var processed = ProcessedSyncOp.Create(
            tenantId,
            op.OpId,
            op.EntityType,
            op.Action,
            SyncOpStatus.Applied,
            op.ClientTimestamp,
            null,
            nextSeq);
        await _db.ProcessedSyncOps.AddAsync(processed, cancellationToken);

        return new SyncPushItemResultDto(op.OpId, "applied", nextSeq, null, null, null);
    }

    private async Task<SyncPushItemResultDto> ProcessAttendanceSessionOpAsync(
        Guid tenantId,
        SyncPushOperationDto op,
        DateTimeOffset clampedTimestamp,
        DateTimeOffset serverTime,
        string userRole,
        Guid userId,
        bool isAdmin,
        bool cutOffPassed,
        TimeSpan? cutOffTime,
        CancellationToken cancellationToken)
    {
        if (!isAdmin && cutOffPassed)
        {
            var cutOffMsg = $"Attendance cut-off passed ({cutOffTime:hh\\:mm}).";
            var rej = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Rejected, op.ClientTimestamp, cutOffMsg);
            await _db.ProcessedSyncOps.AddAsync(rej, cancellationToken);
            return new SyncPushItemResultDto(op.OpId, "rejected", null, "ATTENDANCE_CUTOFF_PASSED", cutOffMsg, null);
        }

        var sessionId = op.Payload.TryGetProperty("sessionId", out var sIdProp) && sIdProp.TryGetGuid(out var parsedSessionId)
            ? parsedSessionId
            : Guid.Empty;
        var session = await _db.Sessions
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, cancellationToken);

        if (session == null)
        {
            var rej = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Rejected, op.ClientTimestamp, "Session not found");
            await _db.ProcessedSyncOps.AddAsync(rej, cancellationToken);
            return new SyncPushItemResultDto(op.OpId, "rejected", null, "SESSION_NOT_FOUND", "Session not found.", null);
        }

        if (session.Status == AttendanceSessionStatus.Locked)
        {
            var rej = ProcessedSyncOp.Create(tenantId, op.OpId, op.EntityType, op.Action, SyncOpStatus.Rejected, op.ClientTimestamp, "Session locked");
            await _db.ProcessedSyncOps.AddAsync(rej, cancellationToken);
            return new SyncPushItemResultDto(op.OpId, "rejected", null, "ATTENDANCE_SESSION_LOCKED", "Session is locked and cannot be edited.", null);
        }

        var approvedLeaveStudentIds = await _db.LeaveRequests
            .Where(l =>
                l.TenantId == tenantId &&
                l.SectionId == session.SectionId &&
                l.Status == LeaveStatus.Approved &&
                l.StartDate <= session.Date &&
                l.EndDate >= session.Date)
            .Select(l => l.StudentId)
            .ToHashSetAsync(cancellationToken);

        var existingEntries = session.Entries.ToDictionary(e => e.StudentId);
        var nextSeq = await _db.NextSyncSeqAsync(cancellationToken);
        int presentCount = 0, absentCount = 0, lateCount = 0, halfDayCount = 0;

        if (op.Payload.TryGetProperty("entries", out var entriesProp) && entriesProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in entriesProp.EnumerateArray())
            {
                var studentId = item.TryGetProperty("studentId", out var stuProp) && stuProp.TryGetGuid(out var parsedStudentId)
                    ? parsedStudentId
                    : Guid.Empty;
                if (studentId == Guid.Empty) continue;
                var statusStr = item.TryGetProperty("status", out var stProp) ? stProp.GetString() : "Present";
                var remarks = item.TryGetProperty("remarks", out var remProp) ? remProp.GetString() : null;

                if (!Enum.TryParse<AttendanceStatus>(statusStr, true, out var newStatus))
                {
                    newStatus = AttendanceStatus.Present;
                }

                if (newStatus == AttendanceStatus.Absent && approvedLeaveStudentIds.Contains(studentId))
                {
                    newStatus = AttendanceStatus.Excused;
                    remarks ??= "Approved Leave";
                }

                switch (newStatus)
                {
                    case AttendanceStatus.Present: presentCount++; break;
                    case AttendanceStatus.Absent: absentCount++; break;
                    case AttendanceStatus.Late: lateCount++; break;
                    case AttendanceStatus.HalfDay: halfDayCount++; break;
                }

                if (existingEntries.TryGetValue(studentId, out var existing))
                {
                    var oldStatus = existing.Status;
                    if (existing.Status != newStatus || existing.Remarks != remarks)
                    {
                        existing.UpdateStatus(newStatus, remarks, clampedTimestamp, nextSeq, userId);

                        var audit = AttendanceAudit.Create(
                            tenantId,
                            existing.Id,
                            session.Id,
                            studentId,
                            oldStatus.ToString(),
                            newStatus.ToString(),
                            userId,
                            userRole,
                            $"Sync batch submission update: {oldStatus} -> {newStatus}",
                            op.OpId);
                        await _db.Audits.AddAsync(audit, cancellationToken);
                    }
                }
                else
                {
                    var entry = AttendanceEntry.Create(
                        tenantId,
                        session.Id,
                        studentId,
                        newStatus,
                        remarks,
                        clampedTimestamp,
                        nextSeq,
                        userId);
                    session.AddEntry(entry);
                    await _db.Entries.AddAsync(entry, cancellationToken);

                    var audit = AttendanceAudit.Create(
                        tenantId,
                        entry.Id,
                        session.Id,
                        studentId,
                        null,
                        newStatus.ToString(),
                        userId,
                        userRole,
                        $"Sync batch submission mark: {newStatus}",
                        op.OpId);
                    await _db.Audits.AddAsync(audit, cancellationToken);
                }

                if (newStatus == AttendanceStatus.Absent)
                {
                    var absEvent = new AbsenceRecordedEvent(
                        tenantId,
                        session.Id,
                        session.SectionId,
                        studentId,
                        session.Date,
                        session.Period,
                        serverTime);
                    await _outboxWriter.EnqueueAsync(absEvent, tenantId, "messaging", cancellationToken);
                }
            }
        }

        session.Submit(userId, serverTime);

        var submittedEvent = new AttendanceSubmittedEvent(
            tenantId,
            session.Id,
            session.SectionId,
            session.Date,
            session.Period,
            userId,
            presentCount + absentCount + lateCount + halfDayCount,
            presentCount,
            absentCount,
            lateCount,
            halfDayCount,
            serverTime);
        await _outboxWriter.EnqueueAsync(submittedEvent, tenantId, "default", cancellationToken);

        var processed = ProcessedSyncOp.Create(
            tenantId,
            op.OpId,
            op.EntityType,
            op.Action,
            SyncOpStatus.Applied,
            op.ClientTimestamp,
            null,
            nextSeq);
        await _db.ProcessedSyncOps.AddAsync(processed, cancellationToken);

        return new SyncPushItemResultDto(op.OpId, "applied", nextSeq, null, null, null);
    }

    private static DateTimeOffset ClampTimestamp(DateTimeOffset clientTime, DateTimeOffset serverTime)
    {
        var lowerBound = serverTime.AddHours(-24);
        var upperBound = serverTime.AddHours(24);

        if (clientTime < lowerBound) return lowerBound;
        if (clientTime > upperBound) return upperBound;
        return clientTime;
    }
}
