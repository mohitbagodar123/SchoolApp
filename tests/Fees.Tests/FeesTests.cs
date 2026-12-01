using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using School.Fees.Application.Commands;
using School.Fees.Application.Queries;
using School.Fees.Contracts.DTOs;
using School.Fees.Contracts.Events;
using School.Fees.Infrastructure.Persistence;
using School.Fees.Infrastructure.Services;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;
using Xunit;

namespace School.Fees.Tests;

public class FeesTests
{
    private static (FeesDbContext db, Guid tenantId, TenantContext tenantContext) CreateInMemory()
    {
        var tenantId = Guid.CreateVersion7();
        var tc = new TenantContext();
        tc.SetTenantId(tenantId);
        var opts = new DbContextOptionsBuilder<FeesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new FeesDbContext(opts, tc), tenantId, tc);
    }

    [Fact]
    public async Task FeeLifecycle_StructurePublishUpiWebhookAndQuestPdfReceipt_ShouldSucceed()
    {
        // Arrange (FEE-001, FEE-002, FEE-003)
        var (db, tenantId, tc) = CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var parent = new TestCurrentUser { TenantId = tenantId, Role = "Parent" };
        var outbox = new TestOutboxWriter();
        var tenantService = new TestTenantService();
        var studentId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var classId = Guid.CreateVersion7();
        var yearId = Guid.CreateVersion7();

        var studentDir = new TestStudentDirectory
        {
            Students = [new StudentSummaryDto(studentId, "ADM-1", "Aarav", "Sharma", "Aarav Sharma", classId, sectionId, "1", null, true)]
        };

        var createStruct = new CreateFeeStructureCommandHandler(db, tc, admin, NullLogger<CreateFeeStructureCommandHandler>.Instance);
        var structRes = await createStruct.HandleAsync(new CreateFeeStructureCommand(
            yearId,
            classId,
            "Class 10",
            "Term 1 (Apr-Jun)",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            "dpsbokaro@sbi",
            [
                new FeeHeadItemDto("Tuition Fee", "Tuition", 10000m),
                new FeeHeadItemDto("Science Lab Fee", "Lab", 2500m)
            ]));

        structRes.IsSuccess.Should().BeTrue();
        structRes.Value.TotalAmount.Should().Be(12500m);

        var genInvoices = new GenerateInvoicesForSectionCommandHandler(
            db, tc, admin, studentDir, NullLogger<GenerateInvoicesForSectionCommandHandler>.Instance);
        var invRes = await genInvoices.HandleAsync(new GenerateInvoicesForSectionCommand(structRes.Value.Id, sectionId));
        invRes.IsSuccess.Should().BeTrue();
        invRes.Value.Should().ContainSingle();
        var invoiceId = invRes.Value[0].Id;

        // Idempotent re-publish should not duplicate
        var invResRepeat = await genInvoices.HandleAsync(new GenerateInvoicesForSectionCommand(structRes.Value.Id, sectionId));
        invResRepeat.Value.Should().BeEmpty();

        // FEE-002: Parent initiates UPI intent
        var initiateUpi = new InitiateUpiPaymentCommandHandler(
            db, tc, parent, tenantService, NullLogger<InitiateUpiPaymentCommandHandler>.Instance);
        var intentRes = await initiateUpi.HandleAsync(new InitiateUpiPaymentCommand(invoiceId));
        intentRes.IsSuccess.Should().BeTrue();
        intentRes.Value.UpiIntentUri.Should().StartWith("upi://pay?pa=dpsbokaro%40sbi");
        intentRes.Value.Amount.Should().Be(12500m);

        // FEE-003: Webhook rejects invalid signature
        var webhookSecret = "test_fee_webhook_secret_123456";
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Fees:WebhookSecret"] = webhookSecret
        }).Build();
        var webhookHandler = new ProcessFeeWebhookCommandHandler(
            db, tc, outbox, config, NullLogger<ProcessFeeWebhookCommandHandler>.Instance);

        var badSig = await webhookHandler.HandleAsync(new ProcessFeeWebhookCommand(
            intentRes.Value.MerchantTransactionRef, "UTR123", "Succeeded", 12500m, "bad_sig"));
        badSig.IsFailure.Should().BeTrue();

        // Valid HMAC signature reconciles invoice & emits event
        var validSig = FeeWebhookCrypto.ComputeSignature(
            webhookSecret,
            intentRes.Value.MerchantTransactionRef,
            "Succeeded",
            "UTR99887766",
            12500m);

        var okWebhook = await webhookHandler.HandleAsync(new ProcessFeeWebhookCommand(
            intentRes.Value.MerchantTransactionRef, "UTR99887766", "Succeeded", 12500m, validSig));
        okWebhook.IsSuccess.Should().BeTrue();
        okWebhook.Value.Status.Should().Be("Paid");
        okWebhook.Value.BalanceAmount.Should().Be(0m);
        outbox.EnqueuedEvents.Should().ContainSingle(e => e.Event is FeePaymentSucceededEvent);

        // QuestPDF receipt generates valid PDF bytes in EN and HI
        var receiptHandler = new GetFeeReceiptDownloadQueryHandler(
            db, tc, tenantService, new QuestPdfFeeReceiptGenerator());
        var pdfEn = await receiptHandler.HandleAsync(new GetFeeReceiptDownloadQuery(intentRes.Value.PaymentId, "en"));
        var pdfHi = await receiptHandler.HandleAsync(new GetFeeReceiptDownloadQuery(intentRes.Value.PaymentId, "hi"));
        pdfEn.IsSuccess.Should().BeTrue();
        pdfEn.Value.FileBytes.Length.Should().BeGreaterThan(1000);
        pdfHi.IsSuccess.Should().BeTrue();
        pdfHi.Value.FileBytes.Length.Should().BeGreaterThan(1000);
    }

    [Fact]
    public async Task OfflinePaymentAndDueReminders_ShouldUpdatePartialBalanceAndQueueReminder()
    {
        // Arrange (FEE-004)
        var (db, tenantId, tc) = CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var outbox = new TestOutboxWriter();
        var createInvoice = new CreateStudentInvoiceCommandHandler(db, tc, admin);

        var inv = await createInvoice.HandleAsync(new CreateStudentInvoiceCommand(
            Guid.CreateVersion7(),
            "Diya Patel",
            "ADM-2",
            "Class 8",
            "Term 2",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            "dps@upi",
            [new FeeHeadItemDto("Tuition", "Tuition", 8000m)]));
        inv.IsSuccess.Should().BeTrue();

        // Partial offline Cash payment
        var offline = new RecordOfflineFeePaymentCommandHandler(db, tc, admin, outbox);
        var partial = await offline.HandleAsync(new RecordOfflineFeePaymentCommand(
            inv.Value.Id, 3000m, "Cash", "CASH-01", "Part payment"));
        partial.IsSuccess.Should().BeTrue();
        partial.Value.Status.Should().Be("Partial");
        partial.Value.BalanceAmount.Should().Be(5000m);

        // Dispatch dues reminder
        var reminder = new DispatchFeeRemindersCommandHandler(db, tc, outbox);
        var remRes = await reminder.HandleAsync(new DispatchFeeRemindersCommand(3));
        remRes.IsSuccess.Should().BeTrue();
        remRes.Value.Should().Be(1);
        outbox.EnqueuedEvents.Should().ContainSingle(e => e.Event is FeeDueReminderEvent);
    }

    [Fact]
    public async Task CreateMultipleStudentInvoices_InSameSession_ShouldGenerateUniqueInvoiceNumbers()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var handler = new CreateStudentInvoiceCommandHandler(db, tc, admin);
        var studentId = Guid.CreateVersion7();

        var invoiceNumbers = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < 10; i++)
        {
            var res = await handler.HandleAsync(new CreateStudentInvoiceCommand(
                studentId,
                "Aarav Sharma",
                "ADM-2026-001",
                "Class 10-A",
                $"Term {i + 1}",
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)),
                "dpsbokaro@sbi",
                [new FeeHeadItemDto("Tuition Fee", "Tuition", 9500m)]));

            res.IsSuccess.Should().BeTrue();
            invoiceNumbers.Add(res.Value.InvoiceNumber).Should().BeTrue();
        }
    }

    [Fact]
    public async Task WebhookWithAmountMismatch_AndOfflineUpiIntent_ShouldFail()
    {
        // Arrange
        var (db, tenantId, tc) = CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var outbox = new TestOutboxWriter();
        var createInvoice = new CreateStudentInvoiceCommandHandler(db, tc, admin);
        var inv = await createInvoice.HandleAsync(new CreateStudentInvoiceCommand(
            Guid.CreateVersion7(),
            "Riya Verma",
            "ADM-99",
            "Class 6",
            "Term 1",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            "dps@upi",
            [new FeeHeadItemDto("Tuition", "Tuition", 5000m)]));
        inv.IsSuccess.Should().BeTrue();

        var intentHandler = new InitiateUpiPaymentCommandHandler(
            db, tc, admin, new TestTenantService(), NullLogger<InitiateUpiPaymentCommandHandler>.Instance);
        var intentRes = await intentHandler.HandleAsync(new InitiateUpiPaymentCommand(inv.Value.Id, 5000m));
        intentRes.IsSuccess.Should().BeTrue();

        const string secret = "test_fee_webhook_secret_123456";
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Fees:WebhookSecret"] = secret
        }).Build();

        var webhookHandler = new ProcessFeeWebhookCommandHandler(
            db, tc, outbox, config, NullLogger<ProcessFeeWebhookCommandHandler>.Instance);

        var forgedAmountSig = FeeWebhookCrypto.ComputeSignature(
            secret, intentRes.Value.MerchantTransactionRef, "Succeeded", "UTR-TAMPERED", 1m);

        var mismatchRes = await webhookHandler.HandleAsync(new ProcessFeeWebhookCommand(
            intentRes.Value.MerchantTransactionRef, "UTR-TAMPERED", "Succeeded", 1m, forgedAmountSig));
        mismatchRes.IsFailure.Should().BeTrue();
        mismatchRes.Error.Code.Should().Be("AMOUNT_MISMATCH");

        // Offline payment must reject UpiIntent
        var offline = new RecordOfflineFeePaymentCommandHandler(db, tc, admin, outbox);
        var upiOfflineRes = await offline.HandleAsync(new RecordOfflineFeePaymentCommand(
            inv.Value.Id, 1000m, "UpiIntent", "REF-1", null));
        upiOfflineRes.IsFailure.Should().BeTrue();
        upiOfflineRes.Error.Code.Should().Be("INVALID_PAYMENT_METHOD");
    }

    private sealed class TestCurrentUser : ICurrentUser
    {
        public Guid? UserId { get; set; } = Guid.CreateVersion7();
        public Guid? TenantId { get; set; }
        public string? Role { get; set; } = "SchoolAdmin";
        public Guid? MembershipId { get; set; } = Guid.CreateVersion7();
        public Guid? DeviceId { get; set; } = Guid.CreateVersion7();
        public int? PermissionVersion { get; set; } = 1;
        public bool IsAuthenticated { get; set; } = true;
    }

    private sealed class TestStudentDirectory : IStudentDirectory
    {
        public List<StudentSummaryDto> Students { get; set; } = [];
        public Task<StudentSummaryDto?> GetStudentByIdAsync(Guid tenantId, Guid studentId, CancellationToken ct = default) =>
            Task.FromResult(Students.FirstOrDefault(s => s.Id == studentId));
        public Task<List<StudentSummaryDto>> GetStudentsBySectionAsync(Guid tenantId, Guid sectionId, CancellationToken ct = default) =>
            Task.FromResult(Students.Where(s => s.SectionId == sectionId).ToList());
        public Task<int> GetActiveStudentCountAsync(Guid tenantId, CancellationToken ct = default) => Task.FromResult(Students.Count);
        public Task<int> GetActiveStaffCountAsync(Guid tenantId, CancellationToken ct = default) => Task.FromResult(5);
    }

    private sealed class TestTenantService : ITenantService
    {
        public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken ct = default) => Task.FromResult(true);
        public Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken ct = default) =>
            Task.FromResult<SchoolDto?>(new SchoolDto(tenantId, "Delhi Public School", "DPS001", "CBSE", "Asia/Kolkata", ["en", "hi"], "Active", null, 1000, 5000, 0, "admin@dps.edu", "+919876543210", DateTimeOffset.UtcNow));
        public Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken ct = default) => Task.FromResult(new List<SchoolDto>());
        public Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, int? smsMonthlyCap, CancellationToken ct = default) => Task.FromResult(true);
        public Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken ct = default) => Task.FromResult(true);
        public Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken ct = default) => Task.FromResult(true);
    }

    private sealed class TestOutboxWriter : IOutboxWriter
    {
        public List<(object Event, string Queue, Guid? TenantId)> EnqueuedEvents { get; } = [];
        public Task EnqueueAsync<TEvent>(TEvent domainEvent, Guid? tenantId = null, string queue = "default", CancellationToken ct = default) where TEvent : class
        {
            EnqueuedEvents.Add((domainEvent, queue, tenantId));
            return Task.CompletedTask;
        }
        public Task EnqueueMessageAsync(OutboxMessage message, CancellationToken ct = default)
        {
            EnqueuedEvents.Add((message, message.Queue, message.TenantId));
            return Task.CompletedTask;
        }
    }
}
