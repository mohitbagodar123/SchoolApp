using FluentValidation;
using Microsoft.EntityFrameworkCore;
using School.Dashboard.Application.Common;
using School.Dashboard.Contracts.DTOs;
using School.Dashboard.Domain.Entities;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Dashboard.Application.Commands;

public record RecordSchoolExpenseCommand(
    string Title,
    string Category,
    decimal Amount,
    DateOnly ExpenseDate,
    string PaymentMode,
    string? VendorName = null,
    string? ReferenceNumber = null,
    string? Notes = null) : ICommand<SchoolExpenseDto>;

public class RecordSchoolExpenseCommandValidator : AbstractValidator<RecordSchoolExpenseCommand>
{
    public RecordSchoolExpenseCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category)
            .NotEmpty()
            .Must(c => SchoolExpense.AllowedCategories.Contains(c.Trim()))
            .WithMessage("Invalid expense category.");
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.PaymentMode)
            .NotEmpty()
            .Must(m => SchoolExpense.AllowedPaymentModes.Contains(m.Trim()))
            .WithMessage("Invalid payment mode.");
        RuleFor(x => x.VendorName).MaximumLength(160);
        RuleFor(x => x.ReferenceNumber).MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class RecordSchoolExpenseCommandHandler : ICommandHandler<RecordSchoolExpenseCommand, SchoolExpenseDto>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public RecordSchoolExpenseCommandHandler(
        IDashboardDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<SchoolExpenseDto>> HandleAsync(
        RecordSchoolExpenseCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!PrincipalFinanceAccessHelper.IsPrincipalOrAdmin(_currentUser))
        {
            return Result<SchoolExpenseDto>.Failure(
                Error.Forbidden("FINANCE_FORBIDDEN", "Only the Principal or School Admin can record school expenses."));
        }

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SchoolExpenseDto>.Failure(
                Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var expense = SchoolExpense.Create(
            tenantId.Value,
            command.Title,
            command.Category,
            command.Amount,
            command.ExpenseDate,
            command.PaymentMode,
            command.VendorName,
            command.ReferenceNumber,
            command.Notes,
            _currentUser.UserId ?? Guid.Empty);

        await _db.SchoolExpenses.AddAsync(expense, cancellationToken).ConfigureAwait(false);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<SchoolExpenseDto>.Success(expense.ToDto());
    }
}

public record VoidSchoolExpenseCommand(Guid ExpenseId, string? Reason = null) : ICommand<bool>;

public class VoidSchoolExpenseCommandHandler : ICommandHandler<VoidSchoolExpenseCommand, bool>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public VoidSchoolExpenseCommandHandler(
        IDashboardDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<bool>> HandleAsync(
        VoidSchoolExpenseCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!PrincipalFinanceAccessHelper.IsPrincipalOrAdmin(_currentUser))
        {
            return Result<bool>.Failure(
                Error.Forbidden("FINANCE_FORBIDDEN", "Only the Principal or School Admin can void school expenses."));
        }

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(
                Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var expense = await _db.SchoolExpenses
            .FirstOrDefaultAsync(x => x.Id == command.ExpenseId && x.TenantId == tenantId.Value, cancellationToken)
            .ConfigureAwait(false);

        if (expense is null)
        {
            return Result<bool>.Failure(Error.NotFound("EXPENSE_NOT_FOUND", "School expense not found."));
        }

        expense.Void(command.Reason, _currentUser.UserId ?? Guid.Empty);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<bool>.Success(true);
    }
}

internal static class PrincipalFinanceAccessHelper
{
    public static bool IsPrincipalOrAdmin(ICurrentUser? currentUser)
    {
        if (currentUser is null || !currentUser.IsAuthenticated)
        {
            return false;
        }

        return string.Equals(currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(currentUser.Role, "Principal", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(currentUser.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase);
    }

    public static SchoolExpenseDto ToDto(this SchoolExpense e) => new(
        e.Id,
        e.Title,
        e.Category,
        e.Amount,
        e.ExpenseDate,
        e.PaymentMode,
        e.VendorName,
        e.ReferenceNumber,
        e.Notes,
        e.IsVoided,
        e.VoidedAt,
        e.VoidReason,
        e.CreatedAt);
}
