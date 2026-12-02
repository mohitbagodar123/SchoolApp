using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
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
using School.Tenancy.Contracts;

namespace School.Fees.Application.Commands;

public record InitiateUpiPaymentCommand(
    Guid InvoiceId,
    decimal? Amount = null) : ICommand<UpiPaymentIntentDto>;

public class InitiateUpiPaymentCommandHandler : ICommandHandler<InitiateUpiPaymentCommand, UpiPaymentIntentDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ITenantService _tenantService;
    private readonly ILogger<InitiateUpiPaymentCommandHandler> _logger;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public InitiateUpiPaymentCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ITenantService tenantService,
        ILogger<InitiateUpiPaymentCommandHandler> logger,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _tenantService = tenantService;
        _logger = logger;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<UpiPaymentIntentDto>> HandleAsync(InitiateUpiPaymentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<UpiPaymentIntentDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var invoice = await _db.FeeInvoices
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == command.InvoiceId && i.TenantId == tenantId.Value, cancellationToken);

        if (invoice is null)
        {
            return Result<UpiPaymentIntentDto>.Failure(Error.NotFound("INVOICE_NOT_FOUND", "Fee invoice not found."));
        }

        if (!string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(_currentUser.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase) &&
            _userDirectory is not null &&
            _guardianLinks is not null)
        {
            var mobile = _currentUser.UserId.HasValue
                ? await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken)
                : null;
            var linked = !string.IsNullOrWhiteSpace(mobile)
                ? await _guardianLinks.GetLinkedStudentsForGuardianMobileAsync(tenantId.Value, mobile, cancellationToken)
                : [];
            if (!linked.Any(s => s.StudentId == invoice.StudentId))
            {
                return Result<UpiPaymentIntentDto>.Failure(Error.Forbidden("ACCESS_DENIED", "You can only initiate payment for your own linked children's invoices."));
            }
        }

        var payable = command.Amount ?? invoice.BalanceAmount;
        if (payable <= 0 || payable > invoice.BalanceAmount)
        {
            return Result<UpiPaymentIntentDto>.Failure(Error.Validation("INVALID_PAYMENT_AMOUNT", "Payable amount must be positive and not exceed balance."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId.Value, cancellationToken);
        var payeeName = school?.Name ?? "Vidyalaya School";
        var merchantRef = $"VIDY{DateTime.UtcNow:yyyyMMdd}{RandomNumberGenerator.GetHexString(12)}";
        var note = $"{invoice.InvoiceNumber} {invoice.TermName}";

        var upiUri = string.Create(
            CultureInfo.InvariantCulture,
            $"upi://pay?pa={Uri.EscapeDataString(invoice.UpiVpa)}&pn={Uri.EscapeDataString(payeeName)}&tr={Uri.EscapeDataString(merchantRef)}&tn={Uri.EscapeDataString(note)}&am={payable:F2}&cu=INR");

        var payment = invoice.CreatePendingUpiPayment(
            payable,
            merchantRef,
            upiUri,
            _currentUser.UserId ?? Guid.Empty);

        await _db.FeePayments.AddAsync(payment, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Initiated UPI payment intent {MerchantRef} for invoice {InvoiceId}", merchantRef, invoice.Id);

        return Result<UpiPaymentIntentDto>.Success(new UpiPaymentIntentDto(
            payment.Id,
            invoice.Id,
            payment.Amount,
            payment.MerchantTransactionRef,
            upiUri,
            invoice.UpiVpa,
            payeeName));
    }
}

public record RecordOfflineFeePaymentCommand(
    Guid InvoiceId,
    decimal Amount,
    string Method,
    string? ReferenceNo = null,
    string? Notes = null) : ICommand<FeeInvoiceDto>;

public class RecordOfflineFeePaymentCommandValidator : AbstractValidator<RecordOfflineFeePaymentCommand>
{
    public RecordOfflineFeePaymentCommandValidator()
    {
        RuleFor(x => x.InvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Method).NotEmpty();
    }
}

public class RecordOfflineFeePaymentCommandHandler : ICommandHandler<RecordOfflineFeePaymentCommand, FeeInvoiceDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;
    private readonly IMessagingService? _messagingService;

    public RecordOfflineFeePaymentCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
        _messagingService = messagingService;
    }

    public async Task<Result<FeeInvoiceDto>> HandleAsync(RecordOfflineFeePaymentCommand command, CancellationToken cancellationToken = default)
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

        if (command.Amount > invoice.BalanceAmount)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("AMOUNT_EXCEEDS_BALANCE", "Payment exceeds remaining invoice balance."));
        }

        if (!Enum.TryParse<PaymentMethod>(command.Method, true, out var method) ||
            !Enum.IsDefined(method) ||
            method == PaymentMethod.UpiIntent)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("INVALID_PAYMENT_METHOD", "Unsupported offline payment method."));
        }

        var now = DateTimeOffset.UtcNow;
        var receiptNo = FeeWebhookCrypto.GenerateReceiptNumber(now);
        var hash = FeeWebhookCrypto.ComputeReceiptHash(tenantId.Value, invoice.Id, receiptNo, command.Amount, now);

        var payment = invoice.RecordOfflinePayment(
            command.Amount,
            method,
            receiptNo,
            hash,
            _currentUser.UserId ?? Guid.Empty,
            command.ReferenceNo,
            command.Notes,
            now);

        await _db.FeePayments.AddAsync(payment, cancellationToken);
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

        if (_messagingService is not null)
        {
            await _messagingService.SendTargetedNotificationAsync(
                tenantId.Value,
                "Fee Payment Receipt",
                $"Received INR {payment.Amount:N2} for {invoice.TermName} (Receipt #{receiptNo}).",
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

        return Result<FeeInvoiceDto>.Success(FeeMapping.ToInvoiceDto(invoice));
    }
}

public record ProcessFeeWebhookCommand(
    string MerchantTransactionRef,
    string ProviderTransactionId,
    string Status,
    decimal Amount,
    string Signature) : ICommand<FeeInvoiceDto>;

public class ProcessFeeWebhookCommandHandler : ICommandHandler<ProcessFeeWebhookCommand, FeeInvoiceDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IOutboxWriter _outboxWriter;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ProcessFeeWebhookCommandHandler> _logger;

    public ProcessFeeWebhookCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        IOutboxWriter outboxWriter,
        IConfiguration configuration,
        ILogger<ProcessFeeWebhookCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _outboxWriter = outboxWriter;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Result<FeeInvoiceDto>> HandleAsync(ProcessFeeWebhookCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var secret = _configuration["Fees:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException("Fees:WebhookSecret must be configured.");
        }

        if (!FeeWebhookCrypto.VerifySignature(secret, command.MerchantTransactionRef, command.Status, command.ProviderTransactionId, command.Amount, command.Signature))
        {
            _logger.LogWarning("Rejected invalid fee webhook signature for ref {MerchantRef}", command.MerchantTransactionRef);
            return Result<FeeInvoiceDto>.Failure(Error.Unauthorized("INVALID_WEBHOOK_SIGNATURE", "Payment webhook signature verification failed."));
        }

        var payment = await _db.FeePayments
            .FirstOrDefaultAsync(p => p.MerchantTransactionRef == command.MerchantTransactionRef, cancellationToken);

        if (payment is null)
        {
            return Result<FeeInvoiceDto>.Failure(Error.NotFound("PAYMENT_NOT_FOUND", "Payment reference not found."));
        }

        if (command.Amount != payment.Amount)
        {
            _logger.LogWarning("Rejected fee webhook amount mismatch for ref {MerchantRef}", command.MerchantTransactionRef);
            return Result<FeeInvoiceDto>.Failure(Error.Validation("AMOUNT_MISMATCH", "Webhook payment amount does not match pending payment."));
        }

        var invoice = await _db.FeeInvoices
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == payment.FeeInvoiceId && i.TenantId == payment.TenantId, cancellationToken);

        if (invoice is null)
        {
            return Result<FeeInvoiceDto>.Failure(Error.NotFound("INVOICE_NOT_FOUND", "Fee invoice not found."));
        }

        // Idempotent replay if already succeeded
        if (payment.Status == PaymentStatus.Succeeded)
        {
            return Result<FeeInvoiceDto>.Success(FeeMapping.ToInvoiceDto(invoice));
        }

        if (!string.IsNullOrWhiteSpace(command.ProviderTransactionId))
        {
            var duplicateProviderTxn = await _db.FeePayments
                .AsNoTracking()
                .AnyAsync(p => p.TenantId == payment.TenantId &&
                               p.Id != payment.Id &&
                               p.ProviderTransactionId == command.ProviderTransactionId,
                    cancellationToken);
            if (duplicateProviderTxn)
            {
                return Result<FeeInvoiceDto>.Failure(Error.Conflict("DUPLICATE_PROVIDER_TXN", "Provider transaction ID has already been reconciled."));
            }
        }

        var now = DateTimeOffset.UtcNow;
        if (string.Equals(command.Status, "Succeeded", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(command.Status, "Paid", StringComparison.OrdinalIgnoreCase))
        {
            var receiptNo = FeeWebhookCrypto.GenerateReceiptNumber(now);
            var hash = FeeWebhookCrypto.ComputeReceiptHash(invoice.TenantId, invoice.Id, receiptNo, payment.Amount, now);
            payment.MarkSucceeded(command.ProviderTransactionId, receiptNo, hash, now);
            invoice.ReconcileSucceededPayment(now);

            await _outboxWriter.EnqueueAsync(new FeePaymentSucceededEvent(
                invoice.TenantId,
                payment.Id,
                invoice.Id,
                invoice.StudentId,
                payment.Amount,
                receiptNo,
                hash,
                now),
                invoice.TenantId,
                "messaging",
                cancellationToken);
        }
        else
        {
            payment.MarkFailed($"Gateway status: {command.Status}", now);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<FeeInvoiceDto>.Success(FeeMapping.ToInvoiceDto(invoice));
    }
}

public record DispatchFeeRemindersCommand(int DaysAhead = 3) : ICommand<int>;

public class DispatchFeeRemindersCommandHandler : ICommandHandler<DispatchFeeRemindersCommand, int>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IOutboxWriter _outboxWriter;
    private readonly IMessagingService? _messagingService;

    public DispatchFeeRemindersCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        IOutboxWriter outboxWriter,
        IMessagingService? messagingService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _outboxWriter = outboxWriter;
        _messagingService = messagingService;
    }

    public async Task<Result<int>> HandleAsync(DispatchFeeRemindersCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<int>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var horizon = today.AddDays(Math.Max(0, command.DaysAhead));

        var dueInvoices = await _db.FeeInvoices
            .Where(i =>
                i.TenantId == tenantId.Value &&
                (i.Status == InvoiceStatus.Pending || i.Status == InvoiceStatus.Partial || i.Status == InvoiceStatus.Overdue) &&
                i.DueDate <= horizon)
            .ToListAsync(cancellationToken);

        foreach (var inv in dueInvoices)
        {
            await _outboxWriter.EnqueueAsync(new FeeDueReminderEvent(
                tenantId.Value,
                inv.Id,
                inv.StudentId,
                inv.StudentName,
                inv.TermName,
                inv.BalanceAmount,
                inv.DueDate,
                now),
                tenantId.Value,
                "messaging",
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (_messagingService is not null)
        {
            foreach (var inv in dueInvoices)
            {
                await _messagingService.SendTargetedNotificationAsync(
                    tenantId.Value,
                    $"Fee Reminder: {inv.TermName}",
                    $"Fee balance of INR {inv.BalanceAmount:N2} for {inv.StudentName} is due on {inv.DueDate:dd MMM yyyy}.",
                    type: "FeeReminder",
                    priority: "Default",
                    audienceType: "Student",
                    targetId: inv.StudentId,
                    targetRoute: "/fees",
                    metadata: new Dictionary<string, string>
                    {
                        ["studentId"] = inv.StudentId.ToString(),
                        ["studentName"] = inv.StudentName
                    },
                    cancellationToken: cancellationToken);
            }
        }

        return Result<int>.Success(dueInvoices.Count);
    }
}

public static class FeeWebhookCrypto
{
    public static string ComputeSignature(
        string secret,
        string merchantTransactionRef,
        string status,
        string providerTransactionId,
        decimal amount)
    {
        var payload = string.Create(
            CultureInfo.InvariantCulture,
            $"{merchantTransactionRef}|{status}|{providerTransactionId}|{amount:F2}");

        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        var hash = HMACSHA256.HashData(keyBytes, payloadBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static bool VerifySignature(
        string secret,
        string merchantTransactionRef,
        string status,
        string providerTransactionId,
        decimal amount,
        string signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        var expected = ComputeSignature(secret, merchantTransactionRef, status, providerTransactionId, amount);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant()));
    }

    public static string GenerateReceiptNumber(DateTimeOffset at)
    {
        var suffix = RandomNumberGenerator.GetHexString(8);
        return $"RCPT-{at:yyyyMMdd}-{suffix}";
    }

    public static string ComputeReceiptHash(Guid tenantId, Guid invoiceId, string receiptNumber, decimal amount, DateTimeOffset paidAt)
    {
        var raw = string.Create(
            CultureInfo.InvariantCulture,
            $"{tenantId:N}|{invoiceId:N}|{receiptNumber}|{amount:F2}|{paidAt:O}");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)))[..16].ToUpperInvariant();
    }
}
