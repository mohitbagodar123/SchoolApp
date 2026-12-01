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

namespace School.Attendance.Application.Commands;

public record CreateAttendanceEditRequestCommand(
    Guid SessionId,
    Guid EntryId,
    Guid StudentId,
    string ProposedStatus,
    string Reason) : ICommand<AttendanceEditRequestDto>;

public class CreateAttendanceEditRequestCommandValidator : AbstractValidator<CreateAttendanceEditRequestCommand>
{
    public CreateAttendanceEditRequestCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty();
        RuleFor(x => x.EntryId).NotEmpty();
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.ProposedStatus).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(5);
    }
}

public class CreateAttendanceEditRequestCommandHandler : ICommandHandler<CreateAttendanceEditRequestCommand, AttendanceEditRequestDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CreateAttendanceEditRequestCommandHandler> _logger;

    public CreateAttendanceEditRequestCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ILogger<CreateAttendanceEditRequestCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<Result<AttendanceEditRequestDto>> HandleAsync(CreateAttendanceEditRequestCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<AttendanceEditRequestDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (!Enum.TryParse<AttendanceStatus>(command.ProposedStatus, true, out var status))
        {
            return Result<AttendanceEditRequestDto>.Failure(Error.Validation("INVALID_STATUS", $"Invalid proposed status '{command.ProposedStatus}'."));
        }

        var entry = await _db.Entries.FirstOrDefaultAsync(
            e => e.Id == command.EntryId &&
                 e.SessionId == command.SessionId &&
                 e.StudentId == command.StudentId &&
                 e.TenantId == tenantId.Value,
            cancellationToken);

        if (entry == null)
        {
            return Result<AttendanceEditRequestDto>.Failure(Error.NotFound("ENTRY_NOT_FOUND", "Attendance entry not found."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;

        var request = AttendanceEditRequest.Create(
            tenantId.Value,
            command.SessionId,
            command.EntryId,
            command.StudentId,
            status,
            command.Reason,
            userId);

        await _db.EditRequests.AddAsync(request, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = new AttendanceEditRequestDto(
            request.Id,
            request.SessionId,
            request.EntryId,
            request.StudentId,
            request.ProposedStatus.ToString(),
            request.Reason,
            request.Status.ToString(),
            request.RequestedByUserId,
            request.DecidedByUserId,
            request.DecidedAt,
            request.DecisionNotes,
            request.CreatedAt);

        return Result<AttendanceEditRequestDto>.Success(dto);
    }
}

public record DecideAttendanceEditRequestCommand(
    Guid RequestId,
    bool IsApproved,
    string? DecisionNotes,
    string? Reason = null) : ICommand<AttendanceEditRequestDto>;

public class DecideAttendanceEditRequestCommandHandler : ICommandHandler<DecideAttendanceEditRequestCommand, AttendanceEditRequestDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<DecideAttendanceEditRequestCommandHandler> _logger;

    public DecideAttendanceEditRequestCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter,
        ILogger<DecideAttendanceEditRequestCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
        _logger = logger;
    }

    public async Task<Result<AttendanceEditRequestDto>> HandleAsync(DecideAttendanceEditRequestCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<AttendanceEditRequestDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var userRole = _currentUser.Role ?? "Teacher";
        var isAdmin = string.Equals(userRole, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(userRole, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

        if (!isAdmin)
        {
            return Result<AttendanceEditRequestDto>.Failure(Error.Validation("UNAUTHORIZED", "Only a School Admin can decide attendance edit requests."));
        }

        var request = await _db.EditRequests.FirstOrDefaultAsync(
            r => r.Id == command.RequestId && r.TenantId == tenantId.Value,
            cancellationToken);

        if (request == null)
        {
            return Result<AttendanceEditRequestDto>.Failure(Error.NotFound("REQUEST_NOT_FOUND", "Edit request not found."));
        }

        if (request.Status != EditRequestStatus.Pending)
        {
            return Result<AttendanceEditRequestDto>.Failure(Error.Conflict("ALREADY_DECIDED", $"Edit request has already been {request.Status}."));
        }

        var adminUserId = _currentUser.UserId ?? Guid.Empty;
        var now = DateTimeOffset.UtcNow;

        if (command.IsApproved)
        {
            // Mandatory reason / notes check (at least 5 characters per ATT-009)
            var reason = command.Reason ?? command.DecisionNotes;
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
            {
                return Result<AttendanceEditRequestDto>.Failure(
                    Error.Validation("REASON_REQUIRED", "Approval of edit request requires a mandatory reason of at least 5 characters."));
            }

            var entry = await _db.Entries
                .Include(e => e.Session)
                .FirstOrDefaultAsync(e => e.Id == request.EntryId && e.TenantId == tenantId.Value, cancellationToken);

            if (entry != null)
            {
                var oldStatus = entry.Status;
                var nextSyncSeq = await _db.NextSyncSeqAsync(cancellationToken);
                entry.UpdateStatus(request.ProposedStatus, entry.Remarks, now, nextSyncSeq, adminUserId);

                // Audit the change
                var audit = AttendanceAudit.Create(
                    tenantId.Value,
                    entry.Id,
                    entry.SessionId,
                    entry.StudentId,
                    oldStatus.ToString(),
                    request.ProposedStatus.ToString(),
                    adminUserId,
                    userRole,
                    reason.Trim(),
                    null);
                await _db.Audits.AddAsync(audit, cancellationToken);

                // Check absence events
                if (oldStatus == AttendanceStatus.Absent && request.ProposedStatus != AttendanceStatus.Absent)
                {
                    var correctedEvent = new AbsenceCorrectedEvent(
                        tenantId.Value,
                        entry.SessionId,
                        entry.Session.SectionId,
                        entry.StudentId,
                        entry.Session.Date,
                        entry.Session.Period,
                        oldStatus.ToString(),
                        request.ProposedStatus.ToString(),
                        now);
                    await _outboxWriter.EnqueueAsync(correctedEvent, tenantId.Value, "messaging", cancellationToken);
                }
                else if (oldStatus != AttendanceStatus.Absent && request.ProposedStatus == AttendanceStatus.Absent)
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
            }

            request.Approve(adminUserId, command.DecisionNotes, now);
        }
        else
        {
            request.Reject(adminUserId, command.DecisionNotes, now);
        }

        await _db.SaveChangesAsync(cancellationToken);

        var dto = new AttendanceEditRequestDto(
            request.Id,
            request.SessionId,
            request.EntryId,
            request.StudentId,
            request.ProposedStatus.ToString(),
            request.Reason,
            request.Status.ToString(),
            request.RequestedByUserId,
            request.DecidedByUserId,
            request.DecidedAt,
            request.DecisionNotes,
            request.CreatedAt);

        return Result<AttendanceEditRequestDto>.Success(dto);
    }
}
