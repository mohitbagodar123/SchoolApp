using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;
using School.Tenancy.Domain.Entities;
using School.Tenancy.Domain.Events;
using SchoolEntity = School.Tenancy.Domain.Entities.School;

namespace School.Tenancy.Application.Commands.Platform;

public record CreateSchoolCommand(
    string Name,
    string Code,
    string Board,
    string TimeZone,
    int MaxStudents,
    int SmsMonthlyCap,
    string ContactEmail,
    string ContactMobile) : ICommand<SchoolDto>;

public class CreateSchoolCommandValidator : AbstractValidator<CreateSchoolCommand>
{
    public CreateSchoolCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).Matches("^[a-zA-Z0-9_-]+$");
        RuleFor(x => x.Board).NotEmpty().MaximumLength(50);
        RuleFor(x => x.TimeZone).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MaxStudents).GreaterThan(0);
        RuleFor(x => x.SmsMonthlyCap).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ContactEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.ContactMobile).NotEmpty().Matches(@"^\+?[0-9]{10,13}$");
    }
}

public class CreateSchoolCommandHandler : ICommandHandler<CreateSchoolCommand, SchoolDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;
    private readonly IOutboxWriter _outbox;
    private readonly ILogger<CreateSchoolCommandHandler> _logger;

    public CreateSchoolCommandHandler(
        ITenancyDbContext db,
        ISystemScope systemScope,
        IOutboxWriter outbox,
        ILogger<CreateSchoolCommandHandler> logger)
    {
        _db = db;
        _systemScope = systemScope;
        _outbox = outbox;
        _logger = logger;
    }

    public async Task<Result<SchoolDto>> HandleAsync(CreateSchoolCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var scope = _systemScope.Begin("Create school via platform administration");

        var codeNormalized = command.Code.Trim().ToUpperInvariant();
        var existing = await _db.Schools
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Code == codeNormalized, cancellationToken);

        if (existing is not null)
        {
            return Result<SchoolDto>.Failure(
                Error.Conflict("SCHOOL_CODE_EXISTS", $"School with code '{codeNormalized}' already exists."));
        }

        var school = new SchoolEntity
        {
            Name = command.Name.Trim(),
            Code = codeNormalized,
            Board = command.Board.Trim(),
            TimeZone = command.TimeZone.Trim(),
            MaxStudents = command.MaxStudents,
            SmsMonthlyCap = command.SmsMonthlyCap,
            ContactEmail = command.ContactEmail.Trim().ToLowerInvariant(),
            ContactMobile = command.ContactMobile.Trim(),
            Status = "Active"
        };

        _db.Schools.Add(school);

        // Also create initial default SchoolSettings for this tenant
        var settings = new SchoolSettings
        {
            TenantId = school.Id,
            AttendanceMode = "Daily",
            CutOffTime = new TimeSpan(11, 0, 0),
            GradingScheme = "Percentage",
            SmsFallbackEnabled = true,
            SupportedLanguages = ["en", "hi"]
        };
        _db.SchoolSettings.Add(settings);

        // Enqueue outbox notification
        var domainEvent = new SchoolCreatedDomainEvent(
            school.Id,
            school.Name,
            school.Code,
            school.ContactEmail,
            school.ContactMobile);

        await _outbox.EnqueueAsync(domainEvent, tenantId: school.Id, cancellationToken: cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("School '{SchoolName}' ({SchoolCode}) created successfully with ID {SchoolId}",
            school.Name, school.Code, school.Id);

        return Result<SchoolDto>.Success(new SchoolDto(
            school.Id,
            school.Name,
            school.Code,
            school.Board,
            school.TimeZone,
            school.Languages,
            school.Status,
            school.SuspensionReason,
            school.MaxStudents,
            school.SmsMonthlyCap,
            school.SmsUsedThisMonth,
            school.ContactEmail,
            school.ContactMobile,
            school.CreatedAt));
    }
}
