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

public record ClassSubjectAssignmentItem(
    Guid SubjectId,
    bool IsElective,
    int DisplayOrder = 0);

public record SetClassSubjectsCommand(
    Guid ClassRoomId,
    List<ClassSubjectAssignmentItem> Items) : ICommand<List<ClassSubjectDto>>;

public class SetClassSubjectsCommandValidator : AbstractValidator<SetClassSubjectsCommand>
{
    public SetClassSubjectsCommandValidator()
    {
        RuleFor(x => x.ClassRoomId).NotEmpty();
        RuleFor(x => x.Items).NotNull();
    }
}

public class SetClassSubjectsCommandHandler : ICommandHandler<SetClassSubjectsCommand, List<ClassSubjectDto>>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<SetClassSubjectsCommandHandler> _logger;

    public SetClassSubjectsCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ILogger<SetClassSubjectsCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<List<ClassSubjectDto>>> HandleAsync(SetClassSubjectsCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<ClassSubjectDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;

        var classExists = await _db.ClassRooms
            .AnyAsync(c => c.Id == command.ClassRoomId && c.TenantId == currentTenantId, cancellationToken);
        if (!classExists)
        {
            return Result<List<ClassSubjectDto>>.Failure(Error.NotFound("CLASS_NOT_FOUND", "Class not found."));
        }

        var existing = await _db.ClassSubjects
            .Where(cs => cs.TenantId == currentTenantId && cs.ClassRoomId == command.ClassRoomId)
            .ToListAsync(cancellationToken);

        var deduped = command.Items
            .Where(i => i.SubjectId != Guid.Empty)
            .GroupBy(i => i.SubjectId)
            .Select((g, idx) =>
            {
                var first = g.First();
                return new ClassSubjectAssignmentItem(first.SubjectId, first.IsElective, first.DisplayOrder > 0 ? first.DisplayOrder : idx + 1);
            })
            .ToList();

        var desiredMap = deduped.ToDictionary(i => i.SubjectId);

        foreach (var item in existing.Where(e => !desiredMap.ContainsKey(e.SubjectId)))
        {
            _db.ClassSubjects.Remove(item);
        }

        var now = DateTimeOffset.UtcNow;
        var existingBySubject = existing.ToDictionary(e => e.SubjectId);
        foreach (var item in deduped)
        {
            if (existingBySubject.TryGetValue(item.SubjectId, out var current))
            {
                current.IsElective = item.IsElective;
                current.DisplayOrder = item.DisplayOrder;
                current.UpdatedAt = now;
            }
            else
            {
                _db.ClassSubjects.Add(new ClassSubject
                {
                    Id = Guid.CreateVersion7(),
                    TenantId = currentTenantId,
                    ClassRoomId = command.ClassRoomId,
                    SubjectId = item.SubjectId,
                    IsElective = item.IsElective,
                    DisplayOrder = item.DisplayOrder,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated class curriculum for class {ClassRoomId} in tenant {TenantId} ({Count} subjects)",
            command.ClassRoomId, currentTenantId, deduped.Count);

        var result = await _db.ClassSubjects
            .AsNoTracking()
            .Where(cs => cs.TenantId == currentTenantId && cs.ClassRoomId == command.ClassRoomId && cs.Subject != null)
            .OrderBy(cs => cs.DisplayOrder)
            .ThenBy(cs => cs.Subject!.Name)
            .Select(cs => new ClassSubjectDto(
                cs.Id,
                cs.ClassRoomId,
                cs.SubjectId,
                cs.Subject!.Name,
                cs.Subject.Code,
                cs.IsElective,
                cs.DisplayOrder))
            .ToListAsync(cancellationToken);

        return Result<List<ClassSubjectDto>>.Success(result);
    }
}
