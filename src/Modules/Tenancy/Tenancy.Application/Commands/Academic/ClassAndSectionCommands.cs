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

public record CreateClassRoomCommand(string Name, int DisplayOrder) : ICommand<ClassRoomDto>;

public class CreateClassRoomCommandValidator : AbstractValidator<CreateClassRoomCommand>
{
    public CreateClassRoomCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}

public class CreateClassRoomCommandHandler : ICommandHandler<CreateClassRoomCommand, ClassRoomDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateClassRoomCommandHandler> _logger;

    public CreateClassRoomCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ILogger<CreateClassRoomCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<ClassRoomDto>> HandleAsync(CreateClassRoomCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ClassRoomDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var existing = await _db.ClassRooms
            .FirstOrDefaultAsync(c => c.Name == command.Name.Trim(), cancellationToken);

        if (existing is not null)
        {
            return Result<ClassRoomDto>.Failure(
                Error.Conflict("CLASS_EXISTS", $"Class '{command.Name}' already exists."));
        }

        var classRoom = new ClassRoom
        {
            TenantId = currentTenantId,
            Name = command.Name.Trim(),
            DisplayOrder = command.DisplayOrder
        };

        _db.ClassRooms.Add(classRoom);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Class '{ClassName}' created for tenant {TenantId}", classRoom.Name, currentTenantId);

        return Result<ClassRoomDto>.Success(new ClassRoomDto(
            classRoom.Id,
            classRoom.Name,
            classRoom.DisplayOrder,
            []));
    }
}

public record CreateSectionCommand(
    Guid ClassRoomId,
    string Name,
    string? RoomNumber,
    int Capacity = 40) : ICommand<SectionDto>;

public class CreateSectionCommandValidator : AbstractValidator<CreateSectionCommand>
{
    public CreateSectionCommandValidator()
    {
        RuleFor(x => x.ClassRoomId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Capacity).GreaterThan(0);
    }
}

public class CreateSectionCommandHandler : ICommandHandler<CreateSectionCommand, SectionDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateSectionCommandHandler> _logger;

    public CreateSectionCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ILogger<CreateSectionCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<SectionDto>> HandleAsync(CreateSectionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SectionDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var classRoom = await _db.ClassRooms
            .FirstOrDefaultAsync(c => c.Id == command.ClassRoomId, cancellationToken);

        if (classRoom is null)
        {
            return Result<SectionDto>.Failure(Error.NotFound("CLASS_NOT_FOUND", "Class not found."));
        }

        var existingSection = await _db.Sections
            .FirstOrDefaultAsync(s => s.ClassRoomId == command.ClassRoomId && s.Name == command.Name.Trim(), cancellationToken);

        if (existingSection is not null)
        {
            return Result<SectionDto>.Failure(
                Error.Conflict("SECTION_EXISTS", $"Section '{command.Name}' already exists in class '{classRoom.Name}'."));
        }

        var section = new Section
        {
            TenantId = currentTenantId,
            ClassRoomId = command.ClassRoomId,
            Name = command.Name.Trim(),
            RoomNumber = command.RoomNumber?.Trim(),
            Capacity = command.Capacity
        };

        _db.Sections.Add(section);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Section '{SectionName}' created for class '{ClassName}'", section.Name, classRoom.Name);

        return Result<SectionDto>.Success(new SectionDto(
            section.Id,
            section.ClassRoomId,
            section.Name,
            section.RoomNumber,
            section.Capacity));
    }
}
