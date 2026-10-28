using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using SchoolEntity = School.Tenancy.Domain.Entities.School;

namespace School.Tenancy.Application.Commands.Platform;

public record SuspendSchoolCommand(Guid SchoolId, string Reason) : ICommand<bool>;

public class SuspendSchoolCommandValidator : AbstractValidator<SuspendSchoolCommand>
{
    public SuspendSchoolCommandValidator()
    {
        RuleFor(x => x.SchoolId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public class SuspendSchoolCommandHandler : ICommandHandler<SuspendSchoolCommand, bool>
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;
    private readonly ILogger<SuspendSchoolCommandHandler> _logger;

    public SuspendSchoolCommandHandler(
        ITenancyDbContext db,
        ISystemScope systemScope,
        ILogger<SuspendSchoolCommandHandler> logger)
    {
        _db = db;
        _systemScope = systemScope;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(SuspendSchoolCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var scope = _systemScope.Begin("Suspend school via platform console");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == command.SchoolId, cancellationToken);
        if (school is null)
        {
            return Result<bool>.Failure(Error.NotFound("SCHOOL_NOT_FOUND", $"School with ID '{command.SchoolId}' was not found."));
        }

        school.Suspend(command.Reason);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogWarning("School '{SchoolName}' ({SchoolId}) suspended. Reason: {Reason}",
            school.Name, school.Id, command.Reason);

        return Result<bool>.Success(true);
    }
}

public record ReactivateSchoolCommand(Guid SchoolId) : ICommand<bool>;

public class ReactivateSchoolCommandHandler : ICommandHandler<ReactivateSchoolCommand, bool>
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;
    private readonly ILogger<ReactivateSchoolCommandHandler> _logger;

    public ReactivateSchoolCommandHandler(
        ITenancyDbContext db,
        ISystemScope systemScope,
        ILogger<ReactivateSchoolCommandHandler> logger)
    {
        _db = db;
        _systemScope = systemScope;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(ReactivateSchoolCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var scope = _systemScope.Begin("Reactivate school via platform console");

        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == command.SchoolId, cancellationToken);
        if (school is null)
        {
            return Result<bool>.Failure(Error.NotFound("SCHOOL_NOT_FOUND", $"School with ID '{command.SchoolId}' was not found."));
        }

        school.Reactivate();
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("School '{SchoolName}' ({SchoolId}) reactivated.", school.Name, school.Id);
        return Result<bool>.Success(true);
    }
}
