using FluentValidation;
using School.Audit.Application.Common;
using School.Audit.Contracts.DTOs;
using School.Audit.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Audit.Application.Commands;

public record RecordAuditEntryCommand(CreateAuditEntryDto Entry) : ICommand<Guid>;

public class RecordAuditEntryCommandValidator : AbstractValidator<RecordAuditEntryCommand>
{
    public RecordAuditEntryCommandValidator()
    {
        RuleFor(x => x.Entry.Action).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Entry.EntityName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Entry.EntityId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Entry.ActorRole).NotEmpty().MaximumLength(50);
    }
}

public class RecordAuditEntryCommandHandler : ICommandHandler<RecordAuditEntryCommand, Guid>
{
    private readonly IAuditDbContext _db;

    public RecordAuditEntryCommandHandler(IAuditDbContext db)
    {
        _db = db;
    }

    public async Task<Result<Guid>> HandleAsync(RecordAuditEntryCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var e = command.Entry;
        var log = AuditLog.Create(
            e.TenantId,
            e.ActorUserId,
            e.ActorRole,
            e.Action,
            e.EntityName,
            e.EntityId,
            e.BeforeStateJson,
            e.AfterStateJson,
            e.IpAddress,
            e.UserAgent,
            e.CorrelationId);

        await _db.AuditLogs.AddAsync(log, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(log.Id);
    }
}
