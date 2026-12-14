using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Contracts;
using School.Records.Application.Common;
using School.Records.Contracts.DTOs;
using School.Records.Domain;
using School.Records.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Commands.Guardians;

public record LinkGuardianCommand(
    Guid StudentId,
    string Mobile,
    string FirstName,
    string LastName,
    string Relationship,
    string? Email,
    string? Address,
    bool IsPrimaryContact = true,
    bool CanPickUp = true) : ICommand<GuardianLinkDto>;

public class LinkGuardianCommandValidator : AbstractValidator<LinkGuardianCommand>
{
    public LinkGuardianCommandValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.Mobile).NotEmpty().Matches(@"^\+?[0-9]{10,13}$");
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Relationship).NotEmpty().MaximumLength(50);
    }
}

public class LinkGuardianCommandHandler : ICommandHandler<LinkGuardianCommand, GuardianLinkDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<LinkGuardianCommandHandler> _logger;
    private readonly IUserProvisioningService? _userProvisioningService;

    public LinkGuardianCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<LinkGuardianCommandHandler> logger,
        IUserProvisioningService? userProvisioningService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
        _userProvisioningService = userProvisioningService;
    }

    public async Task<Result<GuardianLinkDto>> HandleAsync(LinkGuardianCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<GuardianLinkDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == command.StudentId, cancellationToken);
        if (student is null)
        {
            return Result<GuardianLinkDto>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        // Normalized mobile for matching across 10-digit and +91 formats (STU-003)
        var normalizedMobile = IndianMobileNormalizer.Normalize(command.Mobile);
        var candidates = IndianMobileNormalizer.GetMatchCandidates(command.Mobile);

        var guardian = await _db.Guardians
            .Where(g => g.DeletedAt == null && candidates.Contains(g.Mobile))
            .OrderByDescending(g => g.Mobile == normalizedMobile)
            .FirstOrDefaultAsync(cancellationToken);

        if (guardian is null)
        {
            guardian = new Guardian
            {
                TenantId = currentTenantId,
                Mobile = normalizedMobile,
                FirstName = command.FirstName.Trim(),
                LastName = command.LastName.Trim(),
                Email = command.Email?.Trim().ToLowerInvariant(),
                Address = command.Address?.Trim()
            };
            _db.Guardians.Add(guardian);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var existingLink = await _db.GuardianStudentLinks
            .FirstOrDefaultAsync(l => l.StudentId == student.Id && l.GuardianId == guardian.Id, cancellationToken);

        if (existingLink is null)
        {
            existingLink = new GuardianStudentLink
            {
                TenantId = currentTenantId,
                StudentId = student.Id,
                GuardianId = guardian.Id,
                Relationship = command.Relationship.Trim(),
                IsPrimaryContact = command.IsPrimaryContact,
                CanPickUp = command.CanPickUp
            };
            _db.GuardianStudentLinks.Add(existingLink);
            await _db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            existingLink.Relationship = command.Relationship.Trim();
            existingLink.IsPrimaryContact = command.IsPrimaryContact;
            existingLink.CanPickUp = command.CanPickUp;
            await _db.SaveChangesAsync(cancellationToken);
        }

        string? onboardingPin = null;
        if (_userProvisioningService is not null)
        {
            var provResult = await _userProvisioningService.ProvisionOrResetParentAsync(
                new ProvisionParentAccountRequest(
                    TenantId: currentTenantId,
                    GuardianId: guardian.Id,
                    Mobile: guardian.Mobile,
                    Email: guardian.Email,
                    MustChangePassword: true,
                    OverwriteExistingPin: false),
                cancellationToken).ConfigureAwait(false);

            if (provResult.IsSuccess)
            {
                onboardingPin = provResult.Value.TemporaryPin;
            }
            else
            {
                _logger.LogWarning("Could not provision parent login PIN for guardian {GuardianId}: {Error}",
                    guardian.Id, provResult.Error.Code);
            }
        }

        _logger.LogInformation("Linked guardian {GuardianId} to student {StudentId} ({Relationship})",
            guardian.Id, student.Id, existingLink.Relationship);

        return Result<GuardianLinkDto>.Success(new GuardianLinkDto(
            guardian.Id,
            guardian.FullName,
            guardian.Mobile,
            existingLink.Relationship,
            existingLink.IsPrimaryContact,
            existingLink.CanPickUp,
            onboardingPin));
    }
}

public record RecordConsentCommand(
    Guid StudentId,
    Guid GuardianId,
    string Purpose,
    string NoticeVersion,
    string? EvidenceText) : ICommand<ConsentRecordDto>;

public class RecordConsentCommandHandler : ICommandHandler<RecordConsentCommand, ConsentRecordDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<RecordConsentCommandHandler> _logger;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;

    public RecordConsentCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<RecordConsentCommandHandler> logger,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
    }

    public async Task<Result<ConsentRecordDto>> HandleAsync(RecordConsentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ConsentRecordDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;

        if (_currentUser is { IsAuthenticated: true })
        {
            var isAdmin = string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(_currentUser.Role, "Principal", StringComparison.OrdinalIgnoreCase);
            var link = await _db.GuardianStudentLinks
                .AsNoTracking()
                .Include(l => l.Guardian)
                .FirstOrDefaultAsync(l => l.StudentId == command.StudentId && l.GuardianId == command.GuardianId, cancellationToken);

            if (link is null || link.Guardian is null || link.Guardian.DeletedAt != null)
            {
                return Result<ConsentRecordDto>.Failure(Error.Forbidden("LINK_NOT_FOUND", "Guardian is not linked to the specified student."));
            }

            if (!isAdmin)
            {
                var callerMobile = _currentUser.UserId.HasValue && _userDirectory is not null
                    ? await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken)
                    : null;

                if (string.IsNullOrWhiteSpace(callerMobile) ||
                    !string.Equals(callerMobile.Trim(), link.Guardian.Mobile.Trim(), StringComparison.Ordinal))
                {
                    return Result<ConsentRecordDto>.Failure(Error.Forbidden("ACCESS_DENIED", "You can only record consent for your own linked children."));
                }
            }
        }

        // DPDP-001: Record verifiable consent per purpose
        var consent = new ConsentRecord
        {
            TenantId = currentTenantId,
            StudentId = command.StudentId,
            GuardianId = command.GuardianId,
            Purpose = command.Purpose.Trim(),
            NoticeVersion = command.NoticeVersion.Trim(),
            IsGranted = true,
            RecordedAt = DateTimeOffset.UtcNow,
            EvidenceHash = string.IsNullOrWhiteSpace(command.EvidenceText) ? null : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(command.EvidenceText)))
        };

        _db.ConsentRecords.Add(consent);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Recorded consent for Student {StudentId}, Guardian {GuardianId}, Purpose {Purpose}",
            consent.StudentId, consent.GuardianId, consent.Purpose);

        return Result<ConsentRecordDto>.Success(new ConsentRecordDto(
            consent.Id,
            consent.StudentId,
            consent.GuardianId,
            consent.Purpose,
            consent.NoticeVersion,
            consent.IsGranted,
            consent.RecordedAt,
            consent.WithdrawnAt));
    }
}

public record WithdrawConsentCommand(Guid ConsentId) : ICommand<bool>;

public class WithdrawConsentCommandHandler : ICommandHandler<WithdrawConsentCommand, bool>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<WithdrawConsentCommandHandler> _logger;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;

    public WithdrawConsentCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<WithdrawConsentCommandHandler> logger,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
    }

    public async Task<Result<bool>> HandleAsync(WithdrawConsentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var consent = await _db.ConsentRecords.FirstOrDefaultAsync(c => c.Id == command.ConsentId, cancellationToken);
        if (consent is null)
        {
            return Result<bool>.Failure(Error.NotFound("CONSENT_NOT_FOUND", "Consent record not found."));
        }

        if (_currentUser is { IsAuthenticated: true } &&
            !string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(_currentUser.Role, "Principal", StringComparison.OrdinalIgnoreCase))
        {
            var guardian = await _db.Guardians
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == consent.GuardianId && g.DeletedAt == null, cancellationToken);

            var callerMobile = _currentUser.UserId.HasValue && _userDirectory is not null
                ? await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken)
                : null;

            if (guardian is null || string.IsNullOrWhiteSpace(callerMobile) ||
                !string.Equals(IndianMobileNormalizer.Normalize(callerMobile), IndianMobileNormalizer.Normalize(guardian.Mobile), StringComparison.Ordinal))
            {
                return Result<bool>.Failure(Error.Forbidden("ACCESS_DENIED", "You can only withdraw consent recorded under your own guardian account."));
            }
        }

        // STU-010: Withdraw consent
        consent.Withdraw();
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Withdrawn consent {ConsentId} for student {StudentId}", consent.Id, consent.StudentId);
        return Result<bool>.Success(true);
    }
}

public record ResetGuardianPinCommand(Guid GuardianId, string? TemporaryPin = null) : ICommand<ParentCredentialsDto>;

public class ResetGuardianPinCommandValidator : AbstractValidator<ResetGuardianPinCommand>
{
    public ResetGuardianPinCommandValidator()
    {
        RuleFor(x => x.GuardianId).NotEmpty();
        RuleFor(x => x.TemporaryPin)
            .Matches(@"^\d{6}$")
            .When(x => !string.IsNullOrWhiteSpace(x.TemporaryPin))
            .WithMessage("Temporary PIN must be 6 digits.");
    }
}

/// <summary>
/// Issues or resets a parent/guardian's login PIN for parent app access.
/// </summary>
public class ResetGuardianPinCommandHandler : ICommandHandler<ResetGuardianPinCommand, ParentCredentialsDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IUserProvisioningService _userProvisioningService;

    public ResetGuardianPinCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        IUserProvisioningService userProvisioningService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _userProvisioningService = userProvisioningService;
    }

    public async Task<Result<ParentCredentialsDto>> HandleAsync(ResetGuardianPinCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ParentCredentialsDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var guardian = await _db.Guardians
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == command.GuardianId && g.DeletedAt == null, cancellationToken)
            .ConfigureAwait(false);

        if (guardian is null)
        {
            return Result<ParentCredentialsDto>.Failure(Error.NotFound("GUARDIAN_NOT_FOUND", "Guardian not found."));
        }

        var prov = await _userProvisioningService.ProvisionOrResetParentAsync(
            new ProvisionParentAccountRequest(
                TenantId: tenantId.Value,
                GuardianId: guardian.Id,
                Mobile: guardian.Mobile,
                Email: guardian.Email,
                TemporaryPin: command.TemporaryPin,
                MustChangePassword: true,
                OverwriteExistingPin: true),
            cancellationToken).ConfigureAwait(false);

        if (prov.IsFailure)
        {
            return Result<ParentCredentialsDto>.Failure(prov.Error);
        }

        return Result<ParentCredentialsDto>.Success(new ParentCredentialsDto(
            prov.Value.Mobile,
            prov.Value.TemporaryPin,
            prov.Value.MustChangePassword,
            prov.Value.ExistingAccountLinked));
    }
}
