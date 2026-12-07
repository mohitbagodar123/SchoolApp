using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Contracts;
using School.Messaging.Contracts.DTOs;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Messaging.Application.Commands;

public record CreateConcernCommand(
    string RecipientType,
    string Category,
    string Priority,
    string Subject,
    string Description,
    Guid? StudentId = null,
    Guid? SectionId = null,
    bool IsAnonymous = false,
    bool CallbackRequested = false,
    string? CallbackMode = null,
    string? PreferredCallbackSlot = null,
    List<string>? AttachmentUrls = null,
    Guid? OperationId = null) : ICommand<ConcernDetailDto>;

public class CreateConcernCommandValidator : AbstractValidator<CreateConcernCommand>
{
    public CreateConcernCommandValidator()
    {
        RuleFor(x => x.RecipientType)
            .Must(v => Enum.TryParse<ConcernRecipientType>(v, true, out _))
            .WithMessage("Invalid recipient type. Use ClassTeacher, Principal, or SchoolOffice.");
        RuleFor(x => x.Category)
            .Must(v => Enum.TryParse<ConcernCategory>(v, true, out _))
            .WithMessage("Invalid concern category.");
        RuleFor(x => x.Priority)
            .Must(v => string.IsNullOrWhiteSpace(v) || Enum.TryParse<ConcernPriority>(v, true, out _))
            .WithMessage("Invalid priority. Use Normal or Urgent.");
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.PreferredCallbackSlot).MaximumLength(64);
        RuleForEach(x => x.AttachmentUrls)
            .Must(ConcernMapper.IsSafeAttachmentUrl)
            .When(x => x.AttachmentUrls is not null)
            .WithMessage("Attachment URLs must be valid HTTP(S) URLs or internal API paths.");
    }
}

public class CreateConcernCommandHandler : ICommandHandler<CreateConcernCommand, ConcernDetailDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;
    private readonly IStaffDirectory _staffDirectory;
    private readonly IUserDirectory? _userDirectory;
    private readonly IMessagingService? _messagingService;
    private readonly ILogger<CreateConcernCommandHandler> _logger;

    public CreateConcernCommandHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory,
        IStaffDirectory staffDirectory,
        ILogger<CreateConcernCommandHandler> logger,
        IUserDirectory? userDirectory = null,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
        _staffDirectory = staffDirectory;
        _logger = logger;
        _userDirectory = userDirectory;
        _messagingService = messagingService;
    }

    public async Task<Result<ConcernDetailDto>> HandleAsync(CreateConcernCommand command, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<ConcernDetailDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value == Guid.Empty)
        {
            return Result<ConcernDetailDto>.Failure(Error.Unauthorized("AUTH_REQUIRED", "Authenticated user is required."));
        }

        var userId = _currentUser.UserId.Value;
        var tenantId = _tenantContext.TenantId.Value;
        var opId = command.OperationId.HasValue && command.OperationId.Value != Guid.Empty
            ? command.OperationId.Value
            : Guid.CreateVersion7();

        // Idempotent replay check for offline sync
        var existing = await _db.Concerns
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.OperationId == opId, cancellationToken);
        if (existing is not null)
        {
            return Result<ConcernDetailDto>.Success(
                ConcernMapper.ToDetailDto(existing, true, null, "Parent", DateTimeOffset.UtcNow));
        }

        var recipientType = Enum.Parse<ConcernRecipientType>(command.RecipientType, true);
        var category = Enum.Parse<ConcernCategory>(command.Category, true);
        var priority = string.IsNullOrWhiteSpace(command.Priority)
            ? ConcernPriority.Normal
            : Enum.Parse<ConcernPriority>(command.Priority, true);

        CallbackMode? callbackMode = null;
        if (command.CallbackRequested && !string.IsNullOrWhiteSpace(command.CallbackMode))
        {
            if (Enum.TryParse<CallbackMode>(command.CallbackMode, true, out var parsedMode))
            {
                callbackMode = parsedMode;
            }
        }

        Guid? effectiveSectionId = command.SectionId;
        string? studentName = null;
        if (command.StudentId.HasValue && command.StudentId.Value != Guid.Empty)
        {
            var student = await _studentDirectory.GetStudentByIdAsync(tenantId, command.StudentId.Value, cancellationToken);
            if (student is null)
            {
                return Result<ConcernDetailDto>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Selected student was not found."));
            }

            studentName = student.FullName;
            effectiveSectionId ??= student.SectionId;
        }

        var assignedStaffUserId = await ResolveAssigneeUserIdAsync(tenantId, recipientType, effectiveSectionId, cancellationToken);
        var ticketNumber = $"CN-{DateTimeOffset.UtcNow:yyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var concern = Concern.Create(
            tenantId: tenantId,
            operationId: opId,
            ticketNumber: ticketNumber,
            submittedByUserId: userId,
            recipientType: recipientType,
            category: category,
            priority: priority,
            subject: command.Subject,
            description: command.Description,
            studentId: command.StudentId,
            sectionId: effectiveSectionId,
            assignedStaffUserId: assignedStaffUserId,
            isAnonymous: command.IsAnonymous,
            callbackRequested: command.CallbackRequested,
            callbackMode: callbackMode,
            preferredCallbackSlot: command.PreferredCallbackSlot,
            attachmentUrls: command.AttachmentUrls);

        _db.Concerns.Add(concern);
        await _db.SaveChangesAsync(cancellationToken);

        await NotifyAssigneeAsync(tenantId, concern, assignedStaffUserId, cancellationToken);

        _logger.LogInformation(
            "Concern {TicketNumber} created for tenant {TenantId} targeting {RecipientType} (Anonymous={IsAnonymous})",
            concern.TicketNumber, tenantId, recipientType, command.IsAnonymous);

        return Result<ConcernDetailDto>.Success(
            ConcernMapper.ToDetailDto(concern, true, studentName, "Parent", DateTimeOffset.UtcNow));
    }

    private async Task<Guid?> ResolveAssigneeUserIdAsync(
        Guid tenantId,
        ConcernRecipientType recipientType,
        Guid? sectionId,
        CancellationToken cancellationToken)
    {
        if (recipientType == ConcernRecipientType.ClassTeacher && sectionId.HasValue && _userDirectory is not null)
        {
            var teacher = await _staffDirectory.GetClassTeacherForSectionAsync(tenantId, sectionId.Value, cancellationToken);
            if (teacher is not null && !string.IsNullOrWhiteSpace(teacher.Mobile))
            {
                var teacherUserId = await _userDirectory.GetUserIdByMobileAsync(tenantId, teacher.Mobile, cancellationToken);
                if (teacherUserId.HasValue)
                {
                    return teacherUserId.Value;
                }
            }
        }

        if (_userDirectory is not null)
        {
            var role = recipientType == ConcernRecipientType.Principal ? "Principal" : "SchoolAdmin";
            var ids = await _userDirectory.GetUserIdsByRoleAsync(tenantId, role, cancellationToken);
            if (ids.Count > 0)
            {
                return ids[0];
            }
        }

        return null;
    }

    private async Task NotifyAssigneeAsync(
        Guid tenantId,
        Concern concern,
        Guid? assignedStaffUserId,
        CancellationToken cancellationToken)
    {
        if (_messagingService is null)
        {
            return;
        }

        try
        {
            var title = $"New Parent Concern ({concern.TicketNumber})";
            var body = $"{concern.Category}: {concern.Subject}";
            var route = $"/concerns/{concern.Id}";

            if (assignedStaffUserId.HasValue && assignedStaffUserId.Value != Guid.Empty)
            {
                await _messagingService.SendTargetedNotificationAsync(
                    tenantId,
                    title,
                    body,
                    NotificationType.ConcernUpdate.ToString(),
                    concern.Priority == ConcernPriority.Urgent ? "Critical" : "Default",
                    "Individual",
                    specificRecipientIds: [assignedStaffUserId.Value],
                    targetRoute: route,
                    cancellationToken: cancellationToken);
            }
            else
            {
                var role = concern.RecipientType == ConcernRecipientType.Principal ? "Principal" : "SchoolAdmin";
                await _messagingService.SendRoleNotificationAsync(
                    tenantId,
                    role,
                    title,
                    body,
                    NotificationType.ConcernUpdate.ToString(),
                    targetRoute: route,
                    cancellationToken: cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to dispatch notification for concern {TicketNumber}", concern.TicketNumber);
        }
    }
}

public record AddConcernMessageCommand(
    Guid ConcernId,
    string Body,
    List<string>? AttachmentUrls = null,
    bool IsInternalNote = false,
    Guid? OperationId = null) : ICommand<ConcernMessageDto>;

public class AddConcernMessageCommandValidator : AbstractValidator<AddConcernMessageCommand>
{
    public AddConcernMessageCommandValidator()
    {
        RuleFor(x => x.ConcernId).NotEmpty();
        RuleFor(x => x.Body).NotEmpty().MaximumLength(2000);
        RuleForEach(x => x.AttachmentUrls)
            .Must(ConcernMapper.IsSafeAttachmentUrl)
            .When(x => x.AttachmentUrls is not null);
    }
}

public class AddConcernMessageCommandHandler : ICommandHandler<AddConcernMessageCommand, ConcernMessageDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IMessagingService? _messagingService;
    private readonly ILogger<AddConcernMessageCommandHandler> _logger;

    public AddConcernMessageCommandHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ILogger<AddConcernMessageCommandHandler> logger,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _logger = logger;
        _messagingService = messagingService;
    }

    public async Task<Result<ConcernMessageDto>> HandleAsync(AddConcernMessageCommand command, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<ConcernMessageDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var concern = await _db.Concerns
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == command.ConcernId && c.TenantId == tenantId, cancellationToken);

        if (concern is null)
        {
            return Result<ConcernMessageDto>.Failure(Error.NotFound("CONCERN_NOT_FOUND", "Concern not found."));
        }

        var isParent = string.Equals(_currentUser.Role, "Parent", StringComparison.OrdinalIgnoreCase);
        if (isParent && concern.SubmittedByUserId != _currentUser.UserId)
        {
            return Result<ConcernMessageDto>.Failure(Error.Forbidden("FORBIDDEN", "You can only reply to your own concerns."));
        }

        if (concern.Status == ConcernStatus.Closed)
        {
            return Result<ConcernMessageDto>.Failure(Error.Validation("CONCERN_CLOSED", "Cannot reply to a closed concern."));
        }

        var opId = command.OperationId.HasValue && command.OperationId.Value != Guid.Empty
            ? command.OperationId.Value
            : Guid.CreateVersion7();

        var existingMsg = concern.Messages.FirstOrDefault(m => m.OperationId == opId);
        if (existingMsg is not null)
        {
            return Result<ConcernMessageDto>.Success(new ConcernMessageDto(
                existingMsg.Id, existingMsg.ConcernId, existingMsg.SenderUserId, existingMsg.SenderRole,
                existingMsg.SenderDisplayName, existingMsg.Body, existingMsg.AttachmentUrls,
                existingMsg.IsInternalNote, existingMsg.IsSystemEvent, existingMsg.CreatedAt));
        }

        var isInternal = !isParent && command.IsInternalNote;
        var userId = _currentUser.UserId ?? Guid.Empty;
        var displayName = _currentUser.Role ?? "User";
        var message = ConcernMessage.Create(
            tenantId: tenantId,
            concernId: concern.Id,
            operationId: opId,
            senderUserId: userId,
            senderRole: _currentUser.Role ?? "User",
            senderDisplayName: displayName,
            body: command.Body,
            attachmentUrls: command.AttachmentUrls,
            isInternalNote: isInternal);

        concern.AddMessage(message, isStaffReply: !isParent);
        _db.ConcernMessages.Add(message);
        await _db.SaveChangesAsync(cancellationToken);

        if (!isInternal && _messagingService is not null)
        {
            var notifyUserId = isParent ? concern.AssignedStaffUserId : concern.SubmittedByUserId;
            if (notifyUserId.HasValue && notifyUserId.Value != Guid.Empty)
            {
                try
                {
                    await _messagingService.SendTargetedNotificationAsync(
                        tenantId,
                        $"Reply on {concern.TicketNumber}",
                        command.Body.Length > 120 ? command.Body[..117] + "..." : command.Body,
                        NotificationType.ConcernUpdate.ToString(),
                        "Default",
                        "Individual",
                        specificRecipientIds: [notifyUserId.Value],
                        targetRoute: $"/concerns/{concern.Id}",
                        cancellationToken: cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to notify reply on concern {TicketNumber}", concern.TicketNumber);
                }
            }
        }

        return Result<ConcernMessageDto>.Success(new ConcernMessageDto(
            message.Id,
            message.ConcernId,
            message.SenderUserId,
            message.SenderRole,
            concern.IsAnonymous && isParent ? "Anonymous Parent" : message.SenderDisplayName,
            message.Body,
            message.AttachmentUrls,
            message.IsInternalNote,
            message.IsSystemEvent,
            message.CreatedAt));
    }
}

public record EscalateConcernCommand(Guid ConcernId, string Reason) : ICommand<ConcernDetailDto>;

public class EscalateConcernCommandValidator : AbstractValidator<EscalateConcernCommand>
{
    public EscalateConcernCommandValidator()
    {
        RuleFor(x => x.ConcernId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public class EscalateConcernCommandHandler : ICommandHandler<EscalateConcernCommand, ConcernDetailDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IMessagingService? _messagingService;

    public EscalateConcernCommandHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IUserDirectory? userDirectory = null,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _messagingService = messagingService;
    }

    public async Task<Result<ConcernDetailDto>> HandleAsync(EscalateConcernCommand command, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<ConcernDetailDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var concern = await _db.Concerns
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == command.ConcernId && c.TenantId == tenantId, cancellationToken);

        if (concern is null)
        {
            return Result<ConcernDetailDto>.Failure(Error.NotFound("CONCERN_NOT_FOUND", "Concern not found."));
        }

        var now = DateTimeOffset.UtcNow;
        var isParent = string.Equals(_currentUser.Role, "Parent", StringComparison.OrdinalIgnoreCase);
        if (isParent)
        {
            if (concern.SubmittedByUserId != _currentUser.UserId)
            {
                return Result<ConcernDetailDto>.Failure(Error.Forbidden("FORBIDDEN", "You can only escalate your own concerns."));
            }

            if (concern.CreatedAt > now.AddHours(-24))
            {
                return Result<ConcernDetailDto>.Failure(
                    Error.Validation("ESCALATE_TOO_EARLY", "Parents can escalate a concern to the Principal 24 hours after submission."));
            }
        }

        if (concern.Status is ConcernStatus.Resolved or ConcernStatus.Closed)
        {
            return Result<ConcernDetailDto>.Failure(Error.Validation("INVALID_STATUS", "Resolved or closed concerns cannot be escalated."));
        }

        Guid? principalId = null;
        if (_userDirectory is not null)
        {
            var principals = await _userDirectory.GetUserIdsByRoleAsync(tenantId, "Principal", cancellationToken);
            if (principals.Count > 0)
            {
                principalId = principals[0];
            }
        }

        concern.EscalateToPrincipal(principalId, command.Reason);
        var sysMsg = ConcernMessage.Create(
            tenantId,
            concern.Id,
            Guid.CreateVersion7(),
            _currentUser.UserId ?? Guid.Empty,
            _currentUser.Role ?? "System",
            isParent && concern.IsAnonymous ? "Anonymous Parent" : (_currentUser.Role ?? "User"),
            $"Escalated to Principal: {command.Reason.Trim()}",
            isSystemEvent: true);
        concern.AddMessage(sysMsg, isStaffReply: false);
        _db.ConcernMessages.Add(sysMsg);
        await _db.SaveChangesAsync(cancellationToken);

        if (_messagingService is not null)
        {
            await _messagingService.SendRoleNotificationAsync(
                tenantId,
                "Principal",
                $"Escalated Concern ({concern.TicketNumber})",
                $"{concern.Subject} — {command.Reason.Trim()}",
                NotificationType.ConcernUpdate.ToString(),
                targetRoute: $"/concerns/{concern.Id}",
                cancellationToken: cancellationToken);
        }

        return Result<ConcernDetailDto>.Success(
            ConcernMapper.ToDetailDto(concern, isParent, null, null, now));
    }
}

public record UpdateConcernStatusCommand(Guid ConcernId, string Status, string? Note = null) : ICommand<ConcernDetailDto>;

public class UpdateConcernStatusCommandHandler : ICommandHandler<UpdateConcernStatusCommand, ConcernDetailDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IMessagingService? _messagingService;

    public UpdateConcernStatusCommandHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _messagingService = messagingService;
    }

    public async Task<Result<ConcernDetailDto>> HandleAsync(UpdateConcernStatusCommand command, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<ConcernDetailDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var concern = await _db.Concerns
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == command.ConcernId && c.TenantId == tenantId, cancellationToken);

        if (concern is null)
        {
            return Result<ConcernDetailDto>.Failure(Error.NotFound("CONCERN_NOT_FOUND", "Concern not found."));
        }

        var now = DateTimeOffset.UtcNow;
        var isParent = string.Equals(_currentUser.Role, "Parent", StringComparison.OrdinalIgnoreCase);
        var normalized = command.Status.Trim();

        if (isParent)
        {
            if (concern.SubmittedByUserId != _currentUser.UserId)
            {
                return Result<ConcernDetailDto>.Failure(Error.Forbidden("FORBIDDEN", "Access denied."));
            }

            if (string.Equals(normalized, "Closed", StringComparison.OrdinalIgnoreCase))
            {
                concern.Close();
            }
            else if (string.Equals(normalized, "Reopen", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(normalized, "InProgress", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    concern.Reopen(now);
                }
                catch (InvalidOperationException ex)
                {
                    return Result<ConcernDetailDto>.Failure(Error.Validation("REOPEN_INVALID", ex.Message));
                }
            }
            else
            {
                return Result<ConcernDetailDto>.Failure(Error.Forbidden("FORBIDDEN", "Parents can only close or reopen resolved concerns."));
            }
        }
        else
        {
            if (string.Equals(normalized, "InProgress", StringComparison.OrdinalIgnoreCase))
            {
                concern.MarkInProgress();
            }
            else if (string.Equals(normalized, "Resolved", StringComparison.OrdinalIgnoreCase))
            {
                concern.Resolve();
            }
            else if (string.Equals(normalized, "Closed", StringComparison.OrdinalIgnoreCase))
            {
                concern.Close();
            }
            else
            {
                return Result<ConcernDetailDto>.Failure(Error.Validation("INVALID_STATUS", "Unsupported status transition."));
            }
        }

        var eventText = string.IsNullOrWhiteSpace(command.Note)
            ? $"Status updated to {concern.Status}"
            : $"Status updated to {concern.Status}: {command.Note.Trim()}";

        var sysMsg = ConcernMessage.Create(
            tenantId,
            concern.Id,
            Guid.CreateVersion7(),
            _currentUser.UserId ?? Guid.Empty,
            _currentUser.Role ?? "User",
            isParent && concern.IsAnonymous ? "Anonymous Parent" : (_currentUser.Role ?? "User"),
            eventText,
            isSystemEvent: true);
        concern.AddMessage(sysMsg, isStaffReply: false);
        _db.ConcernMessages.Add(sysMsg);
        await _db.SaveChangesAsync(cancellationToken);

        if (!isParent && _messagingService is not null)
        {
            await _messagingService.SendTargetedNotificationAsync(
                tenantId,
                $"Concern {concern.TicketNumber}: {concern.Status}",
                eventText,
                NotificationType.ConcernUpdate.ToString(),
                "Default",
                "Individual",
                specificRecipientIds: [concern.SubmittedByUserId],
                targetRoute: $"/concerns/{concern.Id}",
                cancellationToken: cancellationToken);
        }

        return Result<ConcernDetailDto>.Success(
            ConcernMapper.ToDetailDto(concern, isParent, null, null, now));
    }
}

public record ScheduleCallbackCommand(
    Guid ConcernId,
    DateTimeOffset ScheduledAt,
    string? CallbackMode = null,
    string? Notes = null) : ICommand<ConcernDetailDto>;

public class ScheduleCallbackCommandHandler : ICommandHandler<ScheduleCallbackCommand, ConcernDetailDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IMessagingService? _messagingService;

    public ScheduleCallbackCommandHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _messagingService = messagingService;
    }

    public async Task<Result<ConcernDetailDto>> HandleAsync(ScheduleCallbackCommand command, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<ConcernDetailDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var concern = await _db.Concerns
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == command.ConcernId && c.TenantId == tenantId, cancellationToken);

        if (concern is null)
        {
            return Result<ConcernDetailDto>.Failure(Error.NotFound("CONCERN_NOT_FOUND", "Concern not found."));
        }

        CallbackMode? mode = null;
        if (!string.IsNullOrWhiteSpace(command.CallbackMode) && Enum.TryParse<CallbackMode>(command.CallbackMode, true, out var parsed))
        {
            mode = parsed;
        }

        concern.ScheduleCallback(command.ScheduledAt, mode, command.Notes);
        var modeLabel = (concern.CallbackMode ?? CallbackMode.PhoneCall) == CallbackMode.InPersonVisit
            ? "In-Person Visit"
            : "Phone Call";
        var summary = $"{modeLabel} scheduled for {command.ScheduledAt.ToLocalTime():dd MMM yyyy, hh:mm tt}";
        if (!string.IsNullOrWhiteSpace(command.Notes))
        {
            summary += $" — {command.Notes.Trim()}";
        }

        var sysMsg = ConcernMessage.Create(
            tenantId,
            concern.Id,
            Guid.CreateVersion7(),
            _currentUser.UserId ?? Guid.Empty,
            _currentUser.Role ?? "Staff",
            _currentUser.Role ?? "Staff",
            summary,
            isSystemEvent: true);
        concern.AddMessage(sysMsg, isStaffReply: false);
        _db.ConcernMessages.Add(sysMsg);
        await _db.SaveChangesAsync(cancellationToken);

        if (_messagingService is not null)
        {
            await _messagingService.SendTargetedNotificationAsync(
                tenantId,
                $"Callback Scheduled ({concern.TicketNumber})",
                summary,
                NotificationType.ConcernUpdate.ToString(),
                "Default",
                "Individual",
                specificRecipientIds: [concern.SubmittedByUserId],
                targetRoute: $"/concerns/{concern.Id}",
                cancellationToken: cancellationToken);
        }

        return Result<ConcernDetailDto>.Success(
            ConcernMapper.ToDetailDto(concern, false, null, null, DateTimeOffset.UtcNow));
    }
}
