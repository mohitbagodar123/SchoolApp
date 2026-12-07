using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Contracts;
using School.Messaging.Application.Commands;
using School.Messaging.Application.Common;
using School.Messaging.Contracts;
using School.Messaging.Contracts.DTOs;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Messaging.Infrastructure.Services;

public class ConcernSyncService : IConcernSyncService
{
    private readonly IMessagingDbContext _db;
    private readonly ICommandHandler<CreateConcernCommand, ConcernDetailDto> _createHandler;
    private readonly ISystemScope _systemScope;
    private readonly IUserDirectory? _userDirectory;
    private readonly IMessagingService? _messagingService;
    private readonly ILogger<ConcernSyncService> _logger;

    public ConcernSyncService(
        IMessagingDbContext db,
        ICommandHandler<CreateConcernCommand, ConcernDetailDto> createHandler,
        ISystemScope systemScope,
        ILogger<ConcernSyncService> logger,
        IUserDirectory? userDirectory = null,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _createHandler = createHandler;
        _systemScope = systemScope;
        _logger = logger;
        _userDirectory = userDirectory;
        _messagingService = messagingService;
    }

    public Task<Result<ConcernDetailDto>> SubmitOfflineConcernAsync(
        CreateConcernRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var command = new CreateConcernCommand(
            request.RecipientType,
            request.Category,
            request.Priority,
            request.Subject,
            request.Description,
            request.StudentId,
            request.SectionId,
            request.IsAnonymous,
            request.CallbackRequested,
            request.CallbackMode,
            request.PreferredCallbackSlot,
            request.AttachmentUrls,
            request.OperationId);

        return _createHandler.HandleAsync(command, cancellationToken);
    }

    public async Task<ConcernSlaSummaryDto> ProcessConcernSlaAsync(CancellationToken cancellationToken = default)
    {
        using (_systemScope.Begin("ConcernSyncService.ProcessConcernSlaAsync"))
        {
            var now = DateTimeOffset.UtcNow;
            var escalationCutoff = now.AddHours(-48);
            var autoCloseCutoff = now.AddDays(-7);

            // 1. Auto-escalate Open concerns with no staff reply after 48 hours
            var staleOpenConcerns = await _db.Concerns
                .IgnoreQueryFilters()
                .Include(c => c.Messages)
                .Where(c => c.Status == ConcernStatus.Open
                            && c.FirstStaffReplyAt == null
                            && !c.IsEscalated
                            && c.CreatedAt <= escalationCutoff)
                .ToListAsync(cancellationToken);

            var escalatedCount = 0;
            foreach (var concern in staleOpenConcerns)
            {
                Guid? principalId = null;
                if (_userDirectory is not null)
                {
                    var principals = await _userDirectory.GetUserIdsByRoleAsync(concern.TenantId, "Principal", cancellationToken);
                    if (principals.Count > 0)
                    {
                        principalId = principals[0];
                    }
                }

                concern.EscalateToPrincipal(principalId, "Auto-escalated after 48 hours without staff response.");
                var sysMsg = ConcernMessage.Create(
                    concern.TenantId,
                    concern.Id,
                    Guid.CreateVersion7(),
                    Guid.Empty,
                    "System",
                    "System SLA",
                    "Auto-escalated to Principal after 48 hours without staff response.",
                    isSystemEvent: true);
                concern.AddMessage(sysMsg, isStaffReply: false);
                _db.ConcernMessages.Add(sysMsg);
                escalatedCount++;

                if (_messagingService is not null)
                {
                    try
                    {
                        await _messagingService.SendRoleNotificationAsync(
                            concern.TenantId,
                            "Principal",
                            $"SLA Auto-Escalation ({concern.TicketNumber})",
                            $"{concern.Subject} — unattended for 48 hours.",
                            NotificationType.ConcernUpdate.ToString(),
                            targetRoute: $"/concerns/{concern.Id}",
                            cancellationToken: cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to notify Principal on SLA escalation for {TicketNumber}", concern.TicketNumber);
                    }
                }
            }

            // 2. Auto-close Resolved concerns after 7 days with no parent reopen
            var resolvedToClose = await _db.Concerns
                .IgnoreQueryFilters()
                .Where(c => c.Status == ConcernStatus.Resolved
                            && c.ResolvedAt != null
                            && c.ResolvedAt <= autoCloseCutoff)
                .ToListAsync(cancellationToken);

            var autoClosedCount = 0;
            foreach (var concern in resolvedToClose)
            {
                concern.Close();
                var sysMsg = ConcernMessage.Create(
                    concern.TenantId,
                    concern.Id,
                    Guid.CreateVersion7(),
                    Guid.Empty,
                    "System",
                    "System SLA",
                    "Concern automatically closed 7 days after resolution.",
                    isSystemEvent: true);
                concern.AddMessage(sysMsg, isStaffReply: false);
                _db.ConcernMessages.Add(sysMsg);
                autoClosedCount++;
            }

            if (escalatedCount > 0 || autoClosedCount > 0)
            {
                await _db.SaveChangesAsync(cancellationToken);
                _logger.LogInformation(
                    "Concern SLA processed: {EscalatedCount} auto-escalated, {AutoClosedCount} auto-closed.",
                    escalatedCount, autoClosedCount);
            }

            return new ConcernSlaSummaryDto(escalatedCount, autoClosedCount);
        }
    }
}
