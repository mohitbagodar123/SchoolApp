using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;
using School.Tenancy.Domain.Entities;

namespace School.Tenancy.Application.Commands.Academic;

public record CreateSubjectCommand(
    string Name,
    string Code,
    bool IsElective) : ICommand<SubjectDto>;

public class CreateSubjectCommandValidator : AbstractValidator<CreateSubjectCommand>
{
    public CreateSubjectCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
    }
}

public class CreateSubjectCommandHandler : ICommandHandler<CreateSubjectCommand, SubjectDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateSubjectCommandHandler> _logger;

    public CreateSubjectCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ILogger<CreateSubjectCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<SubjectDto>> HandleAsync(CreateSubjectCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SubjectDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var codeNormalized = command.Code.Trim().ToUpperInvariant();
        var existing = await _db.Subjects
            .FirstOrDefaultAsync(s => s.Code == codeNormalized, cancellationToken);

        if (existing is not null)
        {
            return Result<SubjectDto>.Failure(
                Error.Conflict("SUBJECT_EXISTS", $"Subject with code '{command.Code}' already exists."));
        }

        var subject = new Subject
        {
            TenantId = currentTenantId,
            Name = command.Name.Trim(),
            Code = codeNormalized,
            IsElective = command.IsElective
        };

        _db.Subjects.Add(subject);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Subject '{SubjectName}' ({Code}) created for tenant {TenantId}",
            subject.Name, subject.Code, currentTenantId);

        return Result<SubjectDto>.Success(new SubjectDto(
            subject.Id,
            subject.Name,
            subject.Code,
            subject.IsElective));
    }
}
