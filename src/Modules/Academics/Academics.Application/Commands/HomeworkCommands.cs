using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.Academics.Contracts.Events;
using School.Academics.Domain.Entities;
using School.Identity.Contracts;
using School.Messaging.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Commands;

public record PublishHomeworkCommand(
    Guid SectionId,
    Guid SubjectId,
    string SubjectName,
    string Title,
    string Instructions,
    DateOnly AssignedDate,
    DateOnly DueDate,
    string? AttachmentUrl = null) : ICommand<HomeworkAssignmentDto>;

public class PublishHomeworkCommandValidator : AbstractValidator<PublishHomeworkCommand>
{
    public PublishHomeworkCommandValidator()
    {
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Instructions).MaximumLength(1000);
        RuleFor(x => x.DueDate)
            .GreaterThanOrEqualTo(x => x.AssignedDate)
            .WithMessage("Due date must be on or after assigned date.");
        RuleFor(x => x.AttachmentUrl)
            .MaximumLength(500)
            .Must(url => string.IsNullOrWhiteSpace(url) ||
                         url.StartsWith("/api/v1/", StringComparison.OrdinalIgnoreCase) ||
                         (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                          (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
            .WithMessage("AttachmentUrl must be an HTTP(S) URL or internal API path.");
    }
}

public class PublishHomeworkCommandHandler : ICommandHandler<PublishHomeworkCommand, HomeworkAssignmentDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<PublishHomeworkCommandHandler> _logger;
    private readonly IMessagingService? _messagingService;

    public PublishHomeworkCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter,
        ILogger<PublishHomeworkCommandHandler> logger,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
        _logger = logger;
        _messagingService = messagingService;
    }

    public async Task<Result<HomeworkAssignmentDto>> HandleAsync(PublishHomeworkCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<HomeworkAssignmentDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        var subjectId = command.SubjectId == Guid.Empty ? Guid.CreateVersion7() : command.SubjectId;

        var hw = HomeworkAssignment.Create(
            tenantId.Value,
            command.SectionId,
            subjectId,
            command.SubjectName,
            command.Title,
            command.Instructions,
            command.AssignedDate,
            command.DueDate,
            userId,
            command.AttachmentUrl);

        await _db.HomeworkAssignments.AddAsync(hw, cancellationToken);
        await _outboxWriter.EnqueueAsync(new HomeworkPublishedEvent(
            tenantId.Value,
            hw.Id,
            hw.SectionId,
            hw.SubjectId,
            hw.SubjectName,
            hw.Title,
            hw.DueDate,
            userId,
            hw.CreatedAt,
            hw.AttachmentUrl),
            tenantId.Value,
            "messaging",
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Published homework {HomeworkId} for section {SectionId}", hw.Id, hw.SectionId);

        if (_messagingService is not null)
        {
            var attachments = string.IsNullOrWhiteSpace(hw.AttachmentUrl) ? null : new List<string> { hw.AttachmentUrl };
            var title = $"New {hw.SubjectName} Homework: {hw.Title}";
            var body = $"Due {hw.DueDate:dd MMM yyyy}. {hw.Instructions}";
            await _messagingService.SendSectionNotificationAsync(
                tenantId.Value,
                hw.SectionId,
                title,
                body,
                attachments,
                targetRoute: "/homework",
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        return Result<HomeworkAssignmentDto>.Success(ToDto(hw));
    }

    internal static HomeworkAssignmentDto ToDto(HomeworkAssignment hw) => new(
        hw.Id,
        hw.SectionId,
        hw.SubjectId,
        hw.SubjectName,
        hw.Title,
        hw.Instructions,
        hw.AssignedDate,
        hw.DueDate,
        hw.AttachmentUrl,
        hw.PublishedByUserId,
        hw.CreatedAt,
        hw.Completions.Select(c => new HomeworkCompletionDto(c.StudentId, c.IsCompleted, c.MarkedAt)).ToList());
}

public record MarkHomeworkCompletionCommand(
    Guid HomeworkAssignmentId,
    List<HomeworkCompletionItemDto> Completions) : ICommand<HomeworkAssignmentDto>;

public class MarkHomeworkCompletionCommandHandler : ICommandHandler<MarkHomeworkCompletionCommand, HomeworkAssignmentDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public MarkHomeworkCompletionCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<HomeworkAssignmentDto>> HandleAsync(MarkHomeworkCompletionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<HomeworkAssignmentDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var hw = await _db.HomeworkAssignments
            .Include(h => h.Completions)
            .FirstOrDefaultAsync(h => h.Id == command.HomeworkAssignmentId && h.TenantId == tenantId.Value, cancellationToken);

        if (hw is null)
        {
            return Result<HomeworkAssignmentDto>.Failure(Error.NotFound("HOMEWORK_NOT_FOUND", "Homework assignment not found."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        var now = DateTimeOffset.UtcNow;

        foreach (var item in command.Completions)
        {
            var wasExisting = hw.Completions.Any(c => c.StudentId == item.StudentId);
            var completion = hw.UpsertCompletion(item.StudentId, item.IsCompleted, userId, now);
            if (!wasExisting)
            {
                await _db.HomeworkCompletions.AddAsync(completion, cancellationToken);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<HomeworkAssignmentDto>.Success(PublishHomeworkCommandHandler.ToDto(hw));
    }
}

public record DispatchHomeworkDiaryDigestCommand(DateOnly TargetDate) : ICommand<int>;

public class DispatchHomeworkDiaryDigestCommandHandler : ICommandHandler<DispatchHomeworkDiaryDigestCommand, int>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IOutboxWriter _outboxWriter;

    public DispatchHomeworkDiaryDigestCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        IOutboxWriter outboxWriter)
    {
        _db = db;
        _tenantContext = tenantContext;
        _outboxWriter = outboxWriter;
    }

    public async Task<Result<int>> HandleAsync(DispatchHomeworkDiaryDigestCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<int>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var assignments = await _db.HomeworkAssignments
            .AsNoTracking()
            .Where(h => h.TenantId == tenantId.Value && h.AssignedDate == command.TargetDate)
            .ToListAsync(cancellationToken);

        if (assignments.Count == 0)
        {
            return Result<int>.Success(0);
        }

        var now = DateTimeOffset.UtcNow;
        var bySection = assignments.GroupBy(a => a.SectionId).ToList();

        foreach (var group in bySection)
        {
            var summary = group.Select(a => $"{a.SubjectName}: {a.Title}").ToList();
            await _outboxWriter.EnqueueAsync(new DailyHomeworkDiaryDigestEvent(
                tenantId.Value,
                group.Key,
                command.TargetDate,
                group.Count(),
                summary,
                now),
                tenantId.Value,
                "messaging",
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(bySection.Count);
    }
}
