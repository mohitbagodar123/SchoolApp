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

public record SubmitLeaveRequestCommand(
    Guid StudentId,
    Guid SectionId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Category,
    string Reason,
    string? AttachmentUrl = null) : ICommand<LeaveRequestDto>;

public class SubmitLeaveRequestCommandValidator : AbstractValidator<SubmitLeaveRequestCommand>
{
    public SubmitLeaveRequestCommandValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("End date must be on or after start date.");
        RuleFor(x => x.Category).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public class SubmitLeaveRequestCommandHandler : ICommandHandler<SubmitLeaveRequestCommand, LeaveRequestDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<SubmitLeaveRequestCommandHandler> _logger;

    public SubmitLeaveRequestCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter,
        ILogger<SubmitLeaveRequestCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
        _logger = logger;
    }

    public async Task<Result<LeaveRequestDto>> HandleAsync(SubmitLeaveRequestCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<LeaveRequestDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (!Enum.TryParse<LeaveCategory>(command.Category, true, out var category))
        {
            return Result<LeaveRequestDto>.Failure(Error.Validation("INVALID_LEAVE_CATEGORY", $"Unsupported leave category '{command.Category}'."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        var leave = LeaveRequest.Create(
            tenantId.Value,
            command.StudentId,
            command.SectionId,
            command.StartDate,
            command.EndDate,
            category,
            command.Reason,
            userId,
            command.AttachmentUrl);

        await _db.LeaveRequests.AddAsync(leave, cancellationToken);
        await _outboxWriter.EnqueueAsync(new LeaveRequestedEvent(
            tenantId.Value,
            leave.Id,
            leave.StudentId,
            leave.SectionId,
            leave.StartDate,
            leave.EndDate,
            leave.Category.ToString(),
            leave.CreatedAt),
            tenantId.Value,
            "messaging",
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Submitted leave request {LeaveId} for student {StudentId}", leave.Id, leave.StudentId);

        return Result<LeaveRequestDto>.Success(ToDto(leave));
    }

    internal static LeaveRequestDto ToDto(LeaveRequest leave) => new(
        leave.Id,
        leave.StudentId,
        leave.SectionId,
        leave.StartDate,
        leave.EndDate,
        leave.Category.ToString(),
        leave.Reason,
        leave.AttachmentUrl,
        leave.Status.ToString(),
        leave.RequestedByUserId,
        leave.DecidedByUserId,
        leave.DecidedAt,
        leave.DecisionNotes,
        leave.CreatedAt);
}

public record DecideLeaveRequestCommand(
    Guid LeaveRequestId,
    bool IsApproved,
    string? DecisionNotes = null) : ICommand<LeaveRequestDto>;

public class DecideLeaveRequestCommandValidator : AbstractValidator<DecideLeaveRequestCommand>
{
    public DecideLeaveRequestCommandValidator()
    {
        RuleFor(x => x.LeaveRequestId).NotEmpty();
        RuleFor(x => x.DecisionNotes).MaximumLength(500);
    }
}

public class DecideLeaveRequestCommandHandler : ICommandHandler<DecideLeaveRequestCommand, LeaveRequestDto>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<DecideLeaveRequestCommandHandler> _logger;

    public DecideLeaveRequestCommandHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter,
        ILogger<DecideLeaveRequestCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
        _logger = logger;
    }

    public async Task<Result<LeaveRequestDto>> HandleAsync(DecideLeaveRequestCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<LeaveRequestDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var leave = await _db.LeaveRequests.FirstOrDefaultAsync(
            x => x.Id == command.LeaveRequestId && x.TenantId == tenantId.Value,
            cancellationToken);

        if (leave is null)
        {
            return Result<LeaveRequestDto>.Failure(Error.NotFound("LEAVE_REQUEST_NOT_FOUND", "Leave request not found."));
        }

        if (leave.Status != LeaveStatus.Pending)
        {
            return Result<LeaveRequestDto>.Failure(Error.Validation("LEAVE_ALREADY_DECIDED", $"Leave request is already '{leave.Status}'."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        var now = DateTimeOffset.UtcNow;

        if (command.IsApproved)
        {
            leave.Approve(userId, command.DecisionNotes, now);
        }
        else
        {
            leave.Reject(userId, command.DecisionNotes, now);
        }

        await _outboxWriter.EnqueueAsync(new LeaveDecidedEvent(
            tenantId.Value,
            leave.Id,
            leave.StudentId,
            leave.StartDate,
            leave.EndDate,
            leave.Status.ToString(),
            userId,
            now),
            tenantId.Value,
            "messaging",
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Leave request {LeaveId} decided as {Decision}", leave.Id, leave.Status);

        return Result<LeaveRequestDto>.Success(SubmitLeaveRequestCommandHandler.ToDto(leave));
    }
}
