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

public record CreateAcademicYearCommand(
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool SetAsCurrent) : ICommand<AcademicYearDto>;

public class CreateAcademicYearCommandValidator : AbstractValidator<CreateAcademicYearCommand>
{
    public CreateAcademicYearCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate)
            .WithMessage("End date must be after start date.");
    }
}

public class CreateAcademicYearCommandHandler : ICommandHandler<CreateAcademicYearCommand, AcademicYearDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateAcademicYearCommandHandler> _logger;

    public CreateAcademicYearCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ILogger<CreateAcademicYearCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<AcademicYearDto>> HandleAsync(CreateAcademicYearCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<AcademicYearDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;

        // Check if year with same name exists in tenant
        var existing = await _db.AcademicYears
            .FirstOrDefaultAsync(y => y.Name == command.Name.Trim(), cancellationToken);

        if (existing is not null)
        {
            return Result<AcademicYearDto>.Failure(
                Error.Conflict("YEAR_EXISTS", $"Academic year '{command.Name}' already exists."));
        }

        // Atomic switch if SetAsCurrent per TEN-003
        if (command.SetAsCurrent)
        {
            var currentYears = await _db.AcademicYears
                .Where(y => y.IsCurrent)
                .ToListAsync(cancellationToken);

            foreach (var y in currentYears)
            {
                y.MarkAsInactive();
            }
        }

        var academicYear = new AcademicYear
        {
            TenantId = currentTenantId,
            Name = command.Name.Trim(),
            StartDate = command.StartDate,
            EndDate = command.EndDate,
            IsCurrent = command.SetAsCurrent
        };

        _db.AcademicYears.Add(academicYear);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created Academic Year '{YearName}' for tenant {TenantId} (IsCurrent: {IsCurrent})",
            academicYear.Name, tenantId, academicYear.IsCurrent);

        return Result<AcademicYearDto>.Success(new AcademicYearDto(
            academicYear.Id,
            academicYear.Name,
            academicYear.StartDate,
            academicYear.EndDate,
            academicYear.IsCurrent,
            []));
    }
}

public record SetCurrentAcademicYearCommand(Guid AcademicYearId) : ICommand<bool>;

public class SetCurrentAcademicYearCommandHandler : ICommandHandler<SetCurrentAcademicYearCommand, bool>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<SetCurrentAcademicYearCommandHandler> _logger;

    public SetCurrentAcademicYearCommandHandler(
        ITenancyDbContext db,
        ITenantContext tenantContext,
        ILogger<SetCurrentAcademicYearCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(SetCurrentAcademicYearCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var targetYear = await _db.AcademicYears
            .FirstOrDefaultAsync(y => y.Id == command.AcademicYearId, cancellationToken);

        if (targetYear is null)
        {
            return Result<bool>.Failure(Error.NotFound("YEAR_NOT_FOUND", "Academic year not found."));
        }

        // Atomic switch per TEN-003: previous year becomes non-current atomically
        var otherCurrentYears = await _db.AcademicYears
            .Where(y => y.IsCurrent && y.Id != command.AcademicYearId)
            .ToListAsync(cancellationToken);

        foreach (var year in otherCurrentYears)
        {
            year.MarkAsInactive();
        }

        targetYear.MarkAsCurrent();
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Switched current academic year to '{YearName}' ({YearId})", targetYear.Name, targetYear.Id);
        return Result<bool>.Success(true);
    }
}
