using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Fees.Application.Common;
using School.Fees.Contracts.DTOs;
using School.Fees.Contracts.Events;
using School.Fees.Domain.Enums;
using School.Identity.Contracts;
using School.Messaging.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;

namespace School.Fees.Application.Commands;

public record SubmitUpiUtrCommand(
    Guid PaymentId,
    string UtrNumber,
    string? Notes = null) : ICommand<FeePaymentDto>;

public class SubmitUpiUtrCommandValidator : AbstractValidator<SubmitUpiUtrCommand>
{
    public SubmitUpiUtrCommandValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();
        RuleFor(x => x.UtrNumber)
            .NotEmpty()
            .Must(u => !string.IsNullOrWhiteSpace(u) && u.Trim().Length is >= 8 and <= 30 && u.Trim().All(char.IsLetterOrDigit))
            .WithMessage("UTR / Reference number must be 8 to 30 alphanumeric characters.");
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class SubmitUpiUtrCommandHandler : ICommandHandler<SubmitUpiUtrCommand, FeePaymentDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<SubmitUpiUtrCommandHandler> _logger;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public SubmitUpiUtrCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ILogger<SubmitUpiUtrCommandHandler> logger,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _logger = logger;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<FeePaymentDto>> HandleAsync(SubmitUpiUtrCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<FeePaymentDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var payment = await _db.FeePayments
            .FirstOrDefaultAsync(p => p.Id == command.PaymentId && p.TenantId == tenantId.Value, cancellationToken);

        if (payment is null)
        {
            return Result<FeePaymentDto>.Failure(Error.NotFound("PAYMENT_NOT_FOUND", "Fee payment intent not found."));
        }

        if (!string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(_currentUser.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(_currentUser.Role, "Accountant", StringComparison.OrdinalIgnoreCase) &&
            _userDirectory is not null &&
            _guardianLinks is not null)
        {
            var mobile = _currentUser.UserId.HasValue
                ? await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken)
                : null;
            var linked = !string.IsNullOrWhiteSpace(mobile)
                ? await _guardianLinks.GetLinkedStudentsForGuardianMobileAsync(tenantId.Value, mobile, cancellationToken)
                : [];
            if (!linked.Any(s => s.StudentId == payment.StudentId))
            {
                return Result<FeePaymentDto>.Failure(Error.Forbidden("ACCESS_DENIED", "You can only submit UTR for your own linked children's payments."));
            }
        }

        if (payment.Method != PaymentMethod.UpiIntent)
        {
            return Result<FeePaymentDto>.Failure(Error.Validation("INVALID_PAYMENT_METHOD", "UTR can only be submitted for UPI payments."));
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return Result<FeePaymentDto>.Failure(Error.Validation("INVALID_PAYMENT_STATUS", "UTR has already been submitted or payment is finalized."));
        }

        var normalizedUtr = command.UtrNumber.Trim().ToUpperInvariant();
        var duplicateUtr = await _db.FeePayments
            .AsNoTracking()
            .AnyAsync(p => p.TenantId == tenantId.Value &&
                           p.Id != payment.Id &&
                           p.ProviderTransactionId == normalizedUtr,
                cancellationToken);

        if (duplicateUtr)
        {
            return Result<FeePaymentDto>.Failure(Error.Conflict("DUPLICATE_UTR", "This UTR / Reference number has already been used for another payment."));
        }

        payment.SubmitUtr(normalizedUtr, command.Notes, DateTimeOffset.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Submitted UTR for payment {PaymentId} (Ref {MerchantRef})", payment.Id, payment.MerchantTransactionRef);

        return Result<FeePaymentDto>.Success(FeeMapping.ToPaymentDto(payment));
    }
}

public record VerifyUpiPaymentCommand(
    Guid PaymentId,
    bool Approved,
    string? RejectionReason = null) : ICommand<FeeInvoiceDto>;

public class VerifyUpiPaymentCommandValidator : AbstractValidator<VerifyUpiPaymentCommand>
{
    public VerifyUpiPaymentCommandValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();
        RuleFor(x => x.RejectionReason)
            .NotEmpty()
            .MaximumLength(500)
            .When(x => !x.Approved);
    }
}

public class VerifyUpiPaymentCommandHandler : ICommandHandler<VerifyUpiPaymentCommand, FeeInvoiceDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<VerifyUpiPaymentCommandHandler> _logger;
    private readonly IMessagingService? _messagingService;

    public VerifyUpiPaymentCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter,
        ILogger<VerifyUpiPaymentCommandHandler> logger,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
        _logger = logger;
        _messagingService = messagingService;
    }

    public async Task<Result<FeeInvoiceDto>> HandleAsync(VerifyUpiPaymentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var payment = await _db.FeePayments
            .FirstOrDefaultAsync(p => p.Id == command.PaymentId && p.TenantId == tenantId.Value, cancellationToken);

        if (payment is null)
        {
            return Result<FeeInvoiceDto>.Failure(Error.NotFound("PAYMENT_NOT_FOUND", "Fee payment not found."));
        }

        if (payment.Status != PaymentStatus.PendingVerification)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("INVALID_PAYMENT_STATUS", "Only payments pending verification can be approved or rejected."));
        }

        var invoice = await _db.FeeInvoices
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == payment.FeeInvoiceId && i.TenantId == tenantId.Value, cancellationToken);

        if (invoice is null)
        {
            return Result<FeeInvoiceDto>.Failure(Error.NotFound("INVOICE_NOT_FOUND", "Fee invoice not found."));
        }

        var now = DateTimeOffset.UtcNow;
        var verifierId = _currentUser.UserId ?? Guid.Empty;

        if (command.Approved)
        {
            if (payment.Amount > invoice.BalanceAmount)
            {
                return Result<FeeInvoiceDto>.Failure(Error.Validation("AMOUNT_EXCEEDS_BALANCE", "Payment amount exceeds remaining invoice balance."));
            }

            var receiptNo = FeeWebhookCrypto.GenerateReceiptNumber(now);
            var hash = FeeWebhookCrypto.ComputeReceiptHash(tenantId.Value, invoice.Id, receiptNo, payment.Amount, now);

            payment.ApproveUpi(verifierId, receiptNo, hash, now);
            invoice.ReconcileSucceededPayment(now);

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

            _logger.LogInformation("Approved UPI payment {PaymentId} for invoice {InvoiceId} by user {VerifierId}", payment.Id, invoice.Id, verifierId);

            if (_messagingService is not null)
            {
                await _messagingService.SendTargetedNotificationAsync(
                    tenantId.Value,
                    "Fee Payment Verified",
                    $"Your UPI payment of INR {payment.Amount:N2} for {invoice.TermName} has been verified (Receipt #{receiptNo}).",
                    type: "FeeReceipt",
                    priority: "Default",
                    audienceType: "Student",
                    targetId: invoice.StudentId,
                    targetRoute: "/fees",
                    metadata: new Dictionary<string, string>
                    {
                        ["studentId"] = invoice.StudentId.ToString(),
                        ["studentName"] = invoice.StudentName,
                        ["receiptNo"] = receiptNo
                    },
                    cancellationToken: cancellationToken);
            }
        }
        else
        {
            var reason = command.RejectionReason?.Trim() ?? "UTR could not be verified in bank statement.";
            payment.RejectUpi(verifierId, reason, now);
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Rejected UPI payment {PaymentId} for invoice {InvoiceId} by user {VerifierId}", payment.Id, invoice.Id, verifierId);

            if (_messagingService is not null)
            {
                await _messagingService.SendTargetedNotificationAsync(
                    tenantId.Value,
                    "UPI Payment Verification Failed",
                    $"Your UPI payment of INR {payment.Amount:N2} for {invoice.TermName} could not be verified: {reason}. Please retry with the correct UTR.",
                    type: "FeePaymentRejected",
                    priority: "High",
                    audienceType: "Student",
                    targetId: invoice.StudentId,
                    targetRoute: "/fees",
                    metadata: new Dictionary<string, string>
                    {
                        ["studentId"] = invoice.StudentId.ToString(),
                        ["studentName"] = invoice.StudentName,
                        ["invoiceId"] = invoice.Id.ToString()
                    },
                    cancellationToken: cancellationToken);
            }
        }

        return Result<FeeInvoiceDto>.Success(FeeMapping.ToInvoiceDto(invoice));
    }
}
