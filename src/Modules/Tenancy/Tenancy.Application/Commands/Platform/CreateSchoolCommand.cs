using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.Identity.Contracts;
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
    string ContactEmail,
    string ContactMobile,
    string? PrincipalName = null,
    string? PrincipalEmail = null,
    string? PrincipalMobile = null,
    string? PrincipalTemporaryPassword = null) : ICommand<OnboardSchoolResultDto>;

public class CreateSchoolCommandValidator : AbstractValidator<CreateSchoolCommand>
{
    public CreateSchoolCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).Matches("^[a-zA-Z0-9_-]+$");
        RuleFor(x => x.Board).NotEmpty().MaximumLength(50);
        RuleFor(x => x.TimeZone).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MaxStudents).GreaterThan(0);
        RuleFor(x => x.ContactEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.ContactMobile).NotEmpty().Matches(@"^\+?[0-9]{10,13}$");
        When(x => !string.IsNullOrWhiteSpace(x.PrincipalEmail), () =>
        {
            RuleFor(x => x.PrincipalEmail!).EmailAddress();
        });
        When(x => !string.IsNullOrWhiteSpace(x.PrincipalMobile), () =>
        {
            RuleFor(x => x.PrincipalMobile!).Matches(@"^\+?[0-9]{10,13}$");
        });
        When(x => !string.IsNullOrWhiteSpace(x.PrincipalTemporaryPassword), () =>
        {
            RuleFor(x => x.PrincipalTemporaryPassword!).MinimumLength(8).MaximumLength(128);
        });
    }
}

public class CreateSchoolCommandHandler : ICommandHandler<CreateSchoolCommand, OnboardSchoolResultDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;
    private readonly IOutboxWriter _outbox;
    private readonly IUserProvisioningService _userProvisioning;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;
    private readonly ILogger<CreateSchoolCommandHandler> _logger;

    public CreateSchoolCommandHandler(
        ITenancyDbContext db,
        ISystemScope systemScope,
        IOutboxWriter outbox,
        IUserProvisioningService userProvisioning,
        ICurrentUser currentUser,
        IAuditWriter auditWriter,
        ILogger<CreateSchoolCommandHandler> logger)
    {
        _db = db;
        _systemScope = systemScope;
        _outbox = outbox;
        _userProvisioning = userProvisioning;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
        _logger = logger;
    }

    public async Task<Result<OnboardSchoolResultDto>> HandleAsync(CreateSchoolCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var scope = _systemScope.Begin("Create school via platform administration");

        var codeNormalized = command.Code.Trim().ToUpperInvariant();
        var existing = await _db.Schools
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Code == codeNormalized, cancellationToken);

        if (existing is not null)
        {
            return Result<OnboardSchoolResultDto>.Failure(
                Error.Conflict("SCHOOL_CODE_EXISTS", $"School with code '{codeNormalized}' already exists."));
        }

        var school = new SchoolEntity
        {
            Name = command.Name.Trim(),
            Code = codeNormalized,
            Board = command.Board.Trim(),
            TimeZone = command.TimeZone.Trim(),
            MaxStudents = command.MaxStudents,
            ContactEmail = command.ContactEmail.Trim().ToLowerInvariant(),
            ContactMobile = command.ContactMobile.Trim(),
            Status = "Active"
        };

        var principalEmail = string.IsNullOrWhiteSpace(command.PrincipalEmail)
            ? school.ContactEmail
            : command.PrincipalEmail.Trim().ToLowerInvariant();
        var principalMobile = string.IsNullOrWhiteSpace(command.PrincipalMobile)
            ? school.ContactMobile
            : command.PrincipalMobile.Trim();

        var principalResult = await _userProvisioning.ProvisionSchoolPrincipalAsync(
            school.Id,
            principalEmail,
            principalMobile,
            command.PrincipalTemporaryPassword,
            cancellationToken);

        if (principalResult.IsFailure)
        {
            return Result<OnboardSchoolResultDto>.Failure(principalResult.Error);
        }

        _db.Schools.Add(school);

        // Also create initial default SchoolSettings for this tenant
        var settings = new SchoolSettings
        {
            TenantId = school.Id,
            AttendanceMode = "Daily",
            CutOffTime = new TimeSpan(11, 0, 0),
            GradingScheme = "Percentage",
            SupportedLanguages = ["en", "hi"]
        };
        _db.SchoolSettings.Add(settings);

        // Seed an initial active AcademicYear for the current Indian K-12 cycle (Apr 1 - Mar 31)
        var utcNow = DateTime.UtcNow;
        var startYear = utcNow.Month >= 4 ? utcNow.Year : utcNow.Year - 1;
        var initialAcademicYear = new AcademicYear
        {
            TenantId = school.Id,
            Name = $"{startYear}-{startYear + 1}",
            StartDate = new DateOnly(startYear, 4, 1),
            EndDate = new DateOnly(startYear + 1, 3, 31),
            IsCurrent = true
        };
        _db.AcademicYears.Add(initialAcademicYear);

        // Enqueue outbox notification
        var domainEvent = new SchoolCreatedDomainEvent(
            school.Id,
            school.Name,
            school.Code,
            school.ContactEmail,
            school.ContactMobile);

        await _outbox.EnqueueAsync(domainEvent, tenantId: school.Id, cancellationToken: cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditWriter.WriteAsync(new CreateAuditEntryDto(
            school.Id,
            _currentUser.UserId,
            _currentUser.Role ?? "SuperAdmin",
            "SCHOOL_ONBOARDED",
            "School",
            school.Id.ToString()),
            cancellationToken);

        _logger.LogInformation("School '{SchoolName}' ({SchoolCode}) created successfully with ID {SchoolId}",
            school.Name, school.Code, school.Id);

        var schoolDto = new SchoolDto(
            school.Id,
            school.Name,
            school.Code,
            school.Board,
            school.TimeZone,
            school.Languages,
            school.Status,
            school.SuspensionReason,
            school.MaxStudents,
            school.ContactEmail,
            school.ContactMobile,
            school.CreatedAt);

        return Result<OnboardSchoolResultDto>.Success(new OnboardSchoolResultDto(
            schoolDto,
            principalResult.Value.Email,
            principalResult.Value.Mobile,
            principalResult.Value.TemporaryPassword));
    }
}
