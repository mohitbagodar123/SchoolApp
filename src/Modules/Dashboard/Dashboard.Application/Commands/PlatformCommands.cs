using FluentValidation;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.Dashboard.Contracts.DTOs;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;

namespace School.Dashboard.Application.Commands;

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
    private readonly ITenantService _tenantService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;

    public SuspendSchoolCommandHandler(
        ITenantService tenantService,
        ICurrentUser currentUser,
        IAuditWriter auditWriter)
    {
        _tenantService = tenantService;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
    }

    public async Task<Result<bool>> HandleAsync(SuspendSchoolCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var success = await _tenantService.SuspendSchoolAsync(command.SchoolId, command.Reason, cancellationToken);
        if (!success)
        {
            return Result<bool>.Failure(Error.NotFound("SCHOOL_NOT_FOUND", $"School with ID '{command.SchoolId}' was not found."));
        }

        // PLT-002, PLT-006: Audit suspension
        await _auditWriter.WriteAsync(new CreateAuditEntryDto(
            command.SchoolId,
            _currentUser.UserId,
            _currentUser.Role ?? "PlatformAdmin",
            "SCHOOL_SUSPENDED",
            "School",
            command.SchoolId.ToString(),
            AfterStateJson: System.Text.Json.JsonSerializer.Serialize(new { command.Reason })),
            cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record ReactivateSchoolCommand(Guid SchoolId) : ICommand<bool>;

public class ReactivateSchoolCommandValidator : AbstractValidator<ReactivateSchoolCommand>
{
    public ReactivateSchoolCommandValidator()
    {
        RuleFor(x => x.SchoolId).NotEmpty();
    }
}

public class ReactivateSchoolCommandHandler : ICommandHandler<ReactivateSchoolCommand, bool>
{
    private readonly ITenantService _tenantService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;

    public ReactivateSchoolCommandHandler(
        ITenantService tenantService,
        ICurrentUser currentUser,
        IAuditWriter auditWriter)
    {
        _tenantService = tenantService;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
    }

    public async Task<Result<bool>> HandleAsync(ReactivateSchoolCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var success = await _tenantService.ReactivateSchoolAsync(command.SchoolId, cancellationToken);
        if (!success)
        {
            return Result<bool>.Failure(Error.NotFound("SCHOOL_NOT_FOUND", $"School with ID '{command.SchoolId}' was not found."));
        }

        // PLT-002, PLT-006: Audit reactivation
        await _auditWriter.WriteAsync(new CreateAuditEntryDto(
            command.SchoolId,
            _currentUser.UserId,
            _currentUser.Role ?? "PlatformAdmin",
            "SCHOOL_REACTIVATED",
            "School",
            command.SchoolId.ToString()),
            cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record UpdateSchoolLimitsCommand(
    Guid SchoolId,
    int? MaxStudents = null) : ICommand<bool>;

public class UpdateSchoolLimitsCommandValidator : AbstractValidator<UpdateSchoolLimitsCommand>
{
    public UpdateSchoolLimitsCommandValidator()
    {
        RuleFor(x => x.SchoolId).NotEmpty();
        When(x => x.MaxStudents.HasValue, () =>
        {
            RuleFor(x => x.MaxStudents!.Value).GreaterThan(0);
        });
    }
}

public class UpdateSchoolLimitsCommandHandler : ICommandHandler<UpdateSchoolLimitsCommand, bool>
{
    private readonly ITenantService _tenantService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;

    public UpdateSchoolLimitsCommandHandler(
        ITenantService tenantService,
        ICurrentUser currentUser,
        IAuditWriter auditWriter)
    {
        _tenantService = tenantService;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
    }

    public async Task<Result<bool>> HandleAsync(UpdateSchoolLimitsCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var success = await _tenantService.UpdateSchoolLimitsAsync(
            command.SchoolId,
            command.MaxStudents,
            cancellationToken);

        if (!success)
        {
            return Result<bool>.Failure(Error.NotFound("SCHOOL_NOT_FOUND", $"School with ID '{command.SchoolId}' was not found."));
        }

        // PLT-003, PLT-006: Audit limits update
        await _auditWriter.WriteAsync(new CreateAuditEntryDto(
            command.SchoolId,
            _currentUser.UserId,
            _currentUser.Role ?? "PlatformAdmin",
            "LIMITS_UPDATED",
            "SchoolLimits",
            command.SchoolId.ToString(),
            AfterStateJson: System.Text.Json.JsonSerializer.Serialize(new { command.MaxStudents })),
            cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record ResetPrincipalPasswordCommand(
    Guid SchoolId,
    string? TemporaryPassword = null) : ICommand<ResetPrincipalPasswordResultDto>;

public class ResetPrincipalPasswordCommandValidator : AbstractValidator<ResetPrincipalPasswordCommand>
{
    public ResetPrincipalPasswordCommandValidator()
    {
        RuleFor(x => x.SchoolId).NotEmpty();
        When(x => !string.IsNullOrWhiteSpace(x.TemporaryPassword), () =>
        {
            RuleFor(x => x.TemporaryPassword!).MinimumLength(8).MaximumLength(128);
        });
    }
}

public class ResetPrincipalPasswordCommandHandler : ICommandHandler<ResetPrincipalPasswordCommand, ResetPrincipalPasswordResultDto>
{
    private readonly IUserProvisioningService _userProvisioning;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;
    private readonly ISystemScope _systemScope;

    public ResetPrincipalPasswordCommandHandler(
        IUserProvisioningService userProvisioning,
        ICurrentUser currentUser,
        IAuditWriter auditWriter,
        ISystemScope systemScope)
    {
        _userProvisioning = userProvisioning;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
        _systemScope = systemScope;
    }

    public async Task<Result<ResetPrincipalPasswordResultDto>> HandleAsync(
        ResetPrincipalPasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var resetResult = await _userProvisioning.ResetSchoolPrincipalPasswordAsync(
            command.SchoolId,
            command.TemporaryPassword,
            cancellationToken);

        if (resetResult.IsFailure)
        {
            return Result<ResetPrincipalPasswordResultDto>.Failure(resetResult.Error);
        }

        using (_systemScope.Begin("Audit Principal password reset"))
        {
            await _auditWriter.WriteAsync(new CreateAuditEntryDto(
                command.SchoolId,
                _currentUser.UserId,
                _currentUser.Role ?? "SuperAdmin",
                "PRINCIPAL_PASSWORD_RESET",
                "User",
                resetResult.Value.UserId.ToString()),
                cancellationToken);
        }

        return Result<ResetPrincipalPasswordResultDto>.Success(new ResetPrincipalPasswordResultDto(
            command.SchoolId,
            resetResult.Value.Email,
            resetResult.Value.Mobile,
            resetResult.Value.TemporaryPassword));
    }
}

public record UpdateSchoolBillingCommand(
    Guid SchoolId,
    string PaymentMode,
    string PaymentStatus,
    string SubscriptionPlan,
    string BillingCycle,
    decimal SubscriptionAmount,
    DateOnly? LastPaymentDate = null,
    DateOnly? NextDueDate = null,
    string? PaymentReference = null,
    string? BillingNotes = null) : ICommand<bool>;

public class UpdateSchoolBillingCommandValidator : AbstractValidator<UpdateSchoolBillingCommand>
{
    public UpdateSchoolBillingCommandValidator()
    {
        RuleFor(x => x.SchoolId).NotEmpty();
        RuleFor(x => x.PaymentMode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.PaymentStatus).NotEmpty().MaximumLength(20);
        RuleFor(x => x.SubscriptionPlan).NotEmpty().MaximumLength(50);
        RuleFor(x => x.BillingCycle).NotEmpty().MaximumLength(20);
        RuleFor(x => x.SubscriptionAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PaymentReference).MaximumLength(120);
        RuleFor(x => x.BillingNotes).MaximumLength(500);
    }
}

public class UpdateSchoolBillingCommandHandler : ICommandHandler<UpdateSchoolBillingCommand, bool>
{
    private readonly ITenantService _tenantService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;
    private readonly ISystemScope _systemScope;

    public UpdateSchoolBillingCommandHandler(
        ITenantService tenantService,
        ICurrentUser currentUser,
        IAuditWriter auditWriter,
        ISystemScope systemScope)
    {
        _tenantService = tenantService;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
        _systemScope = systemScope;
    }

    public async Task<Result<bool>> HandleAsync(UpdateSchoolBillingCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var success = await _tenantService.UpdateSchoolBillingAsync(
            command.SchoolId,
            command.PaymentMode,
            command.PaymentStatus,
            command.SubscriptionPlan,
            command.BillingCycle,
            command.SubscriptionAmount,
            command.LastPaymentDate,
            command.NextDueDate,
            command.PaymentReference,
            command.BillingNotes,
            cancellationToken);

        if (!success)
        {
            return Result<bool>.Failure(Error.NotFound("SCHOOL_NOT_FOUND", $"School with ID '{command.SchoolId}' was not found."));
        }

        using (_systemScope.Begin("Audit school billing update"))
        {
            await _auditWriter.WriteAsync(new CreateAuditEntryDto(
                command.SchoolId,
                _currentUser.UserId,
                _currentUser.Role ?? "SuperAdmin",
                "SCHOOL_BILLING_UPDATED",
                "SchoolBilling",
                command.SchoolId.ToString(),
                AfterStateJson: System.Text.Json.JsonSerializer.Serialize(new
                {
                    command.PaymentMode,
                    command.PaymentStatus,
                    command.SubscriptionPlan,
                    command.BillingCycle,
                    command.SubscriptionAmount,
                    command.NextDueDate
                })),
                cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}

public record RecordSchoolPaymentCommand(
    Guid SchoolId,
    decimal Amount,
    string PaymentMode,
    string PaymentStatus,
    DateOnly PaidOn,
    string? PeriodLabel = null,
    string? ReferenceNumber = null,
    string? Notes = null,
    DateOnly? NextDueDate = null) : ICommand<SchoolPaymentDto>;

public class RecordSchoolPaymentCommandValidator : AbstractValidator<RecordSchoolPaymentCommand>
{
    public RecordSchoolPaymentCommandValidator()
    {
        RuleFor(x => x.SchoolId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PaymentMode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.PaymentStatus).NotEmpty().MaximumLength(20);
        RuleFor(x => x.PeriodLabel).MaximumLength(80);
        RuleFor(x => x.ReferenceNumber).MaximumLength(120);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class RecordSchoolPaymentCommandHandler : ICommandHandler<RecordSchoolPaymentCommand, SchoolPaymentDto>
{
    private readonly ITenantService _tenantService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;
    private readonly ISystemScope _systemScope;

    public RecordSchoolPaymentCommandHandler(
        ITenantService tenantService,
        ICurrentUser currentUser,
        IAuditWriter auditWriter,
        ISystemScope systemScope)
    {
        _tenantService = tenantService;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
        _systemScope = systemScope;
    }

    public async Task<Result<SchoolPaymentDto>> HandleAsync(RecordSchoolPaymentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var payment = await _tenantService.RecordSchoolPaymentAsync(
            command.SchoolId,
            command.Amount,
            command.PaymentMode,
            command.PaymentStatus,
            command.PaidOn,
            command.PeriodLabel,
            command.ReferenceNumber,
            command.Notes,
            _currentUser.UserId,
            command.NextDueDate,
            cancellationToken);

        if (payment is null)
        {
            return Result<SchoolPaymentDto>.Failure(Error.NotFound("SCHOOL_NOT_FOUND", $"School with ID '{command.SchoolId}' was not found."));
        }

        using (_systemScope.Begin("Audit school payment recorded"))
        {
            await _auditWriter.WriteAsync(new CreateAuditEntryDto(
                command.SchoolId,
                _currentUser.UserId,
                _currentUser.Role ?? "SuperAdmin",
                "SCHOOL_PAYMENT_RECORDED",
                "SchoolPayment",
                payment.Id.ToString(),
                AfterStateJson: System.Text.Json.JsonSerializer.Serialize(new
                {
                    payment.Amount,
                    payment.PaymentMode,
                    payment.PaymentStatus,
                    payment.PaidOn,
                    payment.PeriodLabel,
                    payment.ReferenceNumber
                })),
                cancellationToken);
        }

        return Result<SchoolPaymentDto>.Success(payment);
    }
}
