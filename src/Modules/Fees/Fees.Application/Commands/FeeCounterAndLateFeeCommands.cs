using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Fees.Application.Common;
using School.Fees.Contracts.DTOs;
using School.Fees.Contracts.Events;
using School.Fees.Domain.Entities;
using School.Fees.Domain.Enums;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;

namespace School.Fees.Application.Commands;

public record ApplyOverdueLateFeesCommand(DateOnly? AsOfDate = null) : ICommand<ApplyLateFeesResultDto>;

public class ApplyOverdueLateFeesCommandHandler : ICommandHandler<ApplyOverdueLateFeesCommand, ApplyLateFeesResultDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<ApplyOverdueLateFeesCommandHandler> _logger;

    public ApplyOverdueLateFeesCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ILogger<ApplyOverdueLateFeesCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<ApplyLateFeesResultDto>> HandleAsync(ApplyOverdueLateFeesCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ApplyLateFeesResultDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var asOf = command.AsOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var now = DateTimeOffset.UtcNow;

        var structuresWithLateFee = await _db.FeeStructures
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value && (s.LateFeeFlatAmount > 0m || s.LateFeePerDayAmount > 0m))
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        if (structuresWithLateFee.Count == 0)
        {
            return Result<ApplyLateFeesResultDto>.Success(new ApplyLateFeesResultDto(0, 0, 0m));
        }

        var structureIds = structuresWithLateFee.Keys.ToList();
        var candidateInvoices = await _db.FeeInvoices
            .Include(i => i.Payments)
            .Where(i => i.TenantId == tenantId.Value
                && i.FeeStructureId.HasValue
                && structureIds.Contains(i.FeeStructureId.Value)
                && i.Status != InvoiceStatus.Paid
                && i.Status != InvoiceStatus.Waived
                && i.DueDate < asOf)
            .ToListAsync(cancellationToken);

        var updatedCount = 0;
        var totalAdded = 0m;

        foreach (var invoice in candidateInvoices)
        {
            if (!invoice.FeeStructureId.HasValue || !structuresWithLateFee.TryGetValue(invoice.FeeStructureId.Value, out var structure))
            {
                continue;
            }

            var targetLateFee = structure.CalculateLateFee(asOf);
            if (targetLateFee <= invoice.LateFeeAmount)
            {
                continue;
            }

            var delta = targetLateFee - invoice.LateFeeAmount;
            if (invoice.ApplyLateFee(targetLateFee, now))
            {
                updatedCount++;
                totalAdded += delta;
            }
        }

        if (updatedCount > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation(
            "Evaluated {Evaluated} overdue invoices for late fees; updated {Updated} (+INR {Added:N2})",
            candidateInvoices.Count, updatedCount, totalAdded);

        return Result<ApplyLateFeesResultDto>.Success(new ApplyLateFeesResultDto(
            candidateInvoices.Count,
            updatedCount,
            totalAdded));
    }
}

public record RecordAdvanceFeeCommand(
    Guid StudentId,
    decimal Amount,
    string Method,
    string? ReferenceNo = null,
    string? Notes = null) : ICommand<StudentFeeCreditEntryDto>;

public class RecordAdvanceFeeCommandValidator : AbstractValidator<RecordAdvanceFeeCommand>
{
    public RecordAdvanceFeeCommandValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Method).NotEmpty().MaximumLength(30);
        RuleFor(x => x.ReferenceNo).MaximumLength(128);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class RecordAdvanceFeeCommandHandler : ICommandHandler<RecordAdvanceFeeCommand, StudentFeeCreditEntryDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ILogger<RecordAdvanceFeeCommandHandler> _logger;

    public RecordAdvanceFeeCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory,
        ILogger<RecordAdvanceFeeCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
        _logger = logger;
    }

    public async Task<Result<StudentFeeCreditEntryDto>> HandleAsync(RecordAdvanceFeeCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StudentFeeCreditEntryDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (!Enum.TryParse<PaymentMethod>(command.Method, true, out var method)
            || !Enum.IsDefined(method)
            || method is PaymentMethod.UpiIntent or PaymentMethod.AdvanceCredit)
        {
            return Result<StudentFeeCreditEntryDto>.Failure(Error.Validation("INVALID_PAYMENT_METHOD", "Unsupported advance payment method."));
        }

        var student = await _studentDirectory.GetStudentByIdAsync(tenantId.Value, command.StudentId, cancellationToken);
        if (student is null)
        {
            return Result<StudentFeeCreditEntryDto>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        var now = DateTimeOffset.UtcNow;
        var receiptNo = $"ADV-{FeeWebhookCrypto.GenerateReceiptNumber(now)}";
        var entry = StudentFeeCreditEntry.RecordDeposit(
            tenantId.Value,
            student.Id,
            student.FullName,
            student.AdmissionNumber,
            command.Amount,
            method,
            receiptNo,
            command.ReferenceNo,
            _currentUser.UserId ?? Guid.Empty,
            command.Notes,
            now);

        await _db.StudentFeeCreditEntries.AddAsync(entry, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Recorded advance fee credit {ReceiptNo} of INR {Amount:N2} for student {StudentId}", receiptNo, command.Amount, student.Id);
        return Result<StudentFeeCreditEntryDto>.Success(CounterMapping.ToCreditDto(entry));
    }
}

public record ApplyStudentCreditToInvoiceCommand(
    Guid InvoiceId,
    decimal? Amount = null,
    string? Notes = null) : ICommand<FeeInvoiceDto>;

public class ApplyStudentCreditToInvoiceCommandValidator : AbstractValidator<ApplyStudentCreditToInvoiceCommand>
{
    public ApplyStudentCreditToInvoiceCommandValidator()
    {
        RuleFor(x => x.InvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0).When(x => x.Amount.HasValue);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class ApplyStudentCreditToInvoiceCommandHandler : ICommandHandler<ApplyStudentCreditToInvoiceCommand, FeeInvoiceDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;

    public ApplyStudentCreditToInvoiceCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
    }

    public async Task<Result<FeeInvoiceDto>> HandleAsync(ApplyStudentCreditToInvoiceCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var invoice = await _db.FeeInvoices
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == command.InvoiceId && i.TenantId == tenantId.Value, cancellationToken);

        if (invoice is null)
        {
            return Result<FeeInvoiceDto>.Failure(Error.NotFound("INVOICE_NOT_FOUND", "Fee invoice not found."));
        }

        if (invoice.BalanceAmount <= 0m)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("INVOICE_ALREADY_PAID", "Invoice has no remaining balance."));
        }

        var availableCredit = await _db.StudentFeeCreditEntries
            .Where(c => c.TenantId == tenantId.Value && c.StudentId == invoice.StudentId)
            .SumAsync(c => c.Amount, cancellationToken);

        if (availableCredit <= 0m)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("NO_AVAILABLE_CREDIT", "Student has no available advance fee credit."));
        }

        var maxApplicable = Math.Min(availableCredit, invoice.BalanceAmount);
        var toApply = command.Amount.HasValue
            ? Math.Min(command.Amount.Value, maxApplicable)
            : maxApplicable;

        if (command.Amount.HasValue && command.Amount.Value > maxApplicable)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("CREDIT_EXCEEDS_AVAILABLE", $"Requested amount exceeds applicable credit (max INR {maxApplicable:N2})."));
        }

        var now = DateTimeOffset.UtcNow;
        var receiptNo = FeeWebhookCrypto.GenerateReceiptNumber(now);
        var hash = FeeWebhookCrypto.ComputeReceiptHash(tenantId.Value, invoice.Id, receiptNo, toApply, now);
        var userId = _currentUser.UserId ?? Guid.Empty;

        var payment = invoice.RecordOfflinePayment(
            toApply,
            PaymentMethod.AdvanceCredit,
            receiptNo,
            hash,
            userId,
            "ADVANCE-CREDIT",
            command.Notes ?? "Applied from student advance fee credit",
            now);

        var debitEntry = StudentFeeCreditEntry.RecordApplication(
            tenantId.Value,
            invoice.StudentId,
            invoice.StudentName,
            invoice.AdmissionNumber,
            toApply,
            invoice.Id,
            receiptNo,
            userId,
            command.Notes ?? $"Applied to invoice {invoice.InvoiceNumber}",
            now);

        await _db.FeePayments.AddAsync(payment, cancellationToken);
        await _db.StudentFeeCreditEntries.AddAsync(debitEntry, cancellationToken);
        await _outboxWriter.EnqueueAsync(new FeePaymentSucceededEvent(
            tenantId.Value,
            payment.Id,
            invoice.Id,
            invoice.StudentId,
            payment.Amount,
            receiptNo,
            hash,
            now),
            tenantId.Value,
            "messaging",
            cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        return Result<FeeInvoiceDto>.Success(FeeMapping.ToInvoiceDto(invoice));
    }
}

public record OpenCashCounterSessionCommand(
    decimal OpeningCashAmount,
    string? OpenedByName = null,
    string? Notes = null) : ICommand<CashCounterSessionDto>;

public class OpenCashCounterSessionCommandValidator : AbstractValidator<OpenCashCounterSessionCommand>
{
    public OpenCashCounterSessionCommandValidator()
    {
        RuleFor(x => x.OpeningCashAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.OpenedByName).MaximumLength(150);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class OpenCashCounterSessionCommandHandler : ICommandHandler<OpenCashCounterSessionCommand, CashCounterSessionDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public OpenCashCounterSessionCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<CashCounterSessionDto>> HandleAsync(OpenCashCounterSessionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<CashCounterSessionDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        var hasOpen = await _db.CashCounterSessions
            .AnyAsync(s => s.TenantId == tenantId.Value
                && s.OpenedByUserId == userId
                && s.Status == CounterSessionStatus.Open,
                cancellationToken);

        if (hasOpen)
        {
            return Result<CashCounterSessionDto>.Failure(Error.Conflict("COUNTER_SESSION_ALREADY_OPEN", "An open cash counter session already exists for this user."));
        }

        var now = DateTimeOffset.UtcNow;
        var session = CashCounterSession.Open(
            tenantId.Value,
            userId,
            command.OpenedByName ?? _currentUser.Role ?? "Counter Staff",
            command.OpeningCashAmount,
            command.Notes,
            now);

        await _db.CashCounterSessions.AddAsync(session, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<CashCounterSessionDto>.Success(CounterMapping.ToSessionDto(session));
    }
}

public record CloseCashCounterSessionCommand(
    Guid SessionId,
    decimal DeclaredCashAmount,
    string? Notes = null) : ICommand<CashCounterSessionDto>;

public class CloseCashCounterSessionCommandValidator : AbstractValidator<CloseCashCounterSessionCommand>
{
    public CloseCashCounterSessionCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty();
        RuleFor(x => x.DeclaredCashAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class CloseCashCounterSessionCommandHandler : ICommandHandler<CloseCashCounterSessionCommand, CashCounterSessionDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public CloseCashCounterSessionCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<CashCounterSessionDto>> HandleAsync(CloseCashCounterSessionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<CashCounterSessionDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var session = await _db.CashCounterSessions
            .FirstOrDefaultAsync(s => s.Id == command.SessionId && s.TenantId == tenantId.Value, cancellationToken);

        if (session is null)
        {
            return Result<CashCounterSessionDto>.Failure(Error.NotFound("COUNTER_SESSION_NOT_FOUND", "Cash counter session not found."));
        }

        if (session.Status == CounterSessionStatus.Closed)
        {
            return Result<CashCounterSessionDto>.Failure(Error.Conflict("COUNTER_SESSION_CLOSED", "Cash counter session is already closed."));
        }

        var closedAt = DateTimeOffset.UtcNow;
        var totals = await CounterMapping.ComputeExpectedTotalsAsync(
            _db, tenantId.Value, session.OpenedByUserId, session.OpenedAt, closedAt, cancellationToken);

        session.Close(
            _currentUser.UserId ?? Guid.Empty,
            command.DeclaredCashAmount,
            totals.Cash,
            totals.Upi,
            totals.Card,
            totals.Cheque,
            totals.NetBanking,
            command.Notes,
            closedAt);

        await _db.SaveChangesAsync(cancellationToken);

        return Result<CashCounterSessionDto>.Success(CounterMapping.ToSessionDto(session));
    }
}

internal static class CounterMapping
{
    public static StudentFeeCreditEntryDto ToCreditDto(StudentFeeCreditEntry e) => new(
        e.Id,
        e.StudentId,
        e.StudentName,
        e.AdmissionNumber,
        e.EntryType.ToString(),
        e.Amount,
        e.Method.ToString(),
        e.ReceiptNumber,
        e.ReferenceNo,
        e.FeeInvoiceId,
        e.Notes,
        e.OccurredAt);

    public static CashCounterSessionDto ToSessionDto(CashCounterSession s) => new(
        s.Id,
        s.OpenedByUserId,
        s.OpenedByName,
        s.OpenedAt,
        s.OpeningCashAmount,
        s.ClosedByUserId,
        s.ClosedAt,
        s.DeclaredCashAmount,
        s.ExpectedCashAmount,
        s.ExpectedUpiAmount,
        s.ExpectedCardAmount,
        s.ExpectedChequeAmount,
        s.ExpectedNetBankingAmount,
        s.VarianceAmount,
        s.Status.ToString(),
        s.Notes);

    public static async Task<(decimal Cash, decimal Upi, decimal Card, decimal Cheque, decimal NetBanking)> ComputeExpectedTotalsAsync(
        IFeesDbContext db,
        Guid tenantId,
        Guid collectedByUserId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var invoicePayments = await db.FeePayments
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId
                && p.Status == PaymentStatus.Succeeded
                && p.CollectedByUserId == collectedByUserId
                && p.PaidAt >= from
                && p.PaidAt <= to)
            .Select(p => new { p.Method, p.Amount })
            .ToListAsync(cancellationToken);

        var advanceDeposits = await db.StudentFeeCreditEntries
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId
                && c.EntryType == CreditEntryType.AdvanceDeposit
                && c.CollectedByUserId == collectedByUserId
                && c.OccurredAt >= from
                && c.OccurredAt <= to)
            .Select(c => new { c.Method, c.Amount })
            .ToListAsync(cancellationToken);

        decimal Sum(PaymentMethod method) =>
            invoicePayments.Where(p => p.Method == method).Sum(p => p.Amount)
            + advanceDeposits.Where(c => c.Method == method).Sum(c => c.Amount);

        return (
            Sum(PaymentMethod.Cash),
            Sum(PaymentMethod.UpiIntent),
            Sum(PaymentMethod.Card),
            Sum(PaymentMethod.Cheque),
            Sum(PaymentMethod.NetBanking));
    }
}
