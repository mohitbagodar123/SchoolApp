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

    [Fact]
    public async Task FeeStructure_CreateUpdateClassPublishAndDelete_ShouldSucceed()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var classId = Guid.CreateVersion7();
        var secA = Guid.CreateVersion7();
        var secB = Guid.CreateVersion7();
        var yearId = Guid.CreateVersion7();

        var studentDir = new TestStudentDirectory
        {
            Students =
            [
                new StudentSummaryDto(Guid.CreateVersion7(), "ADM-101", "Aarav", "Sharma", "Aarav Sharma", classId, secA, "1", null, true),
                new StudentSummaryDto(Guid.CreateVersion7(), "ADM-102", "Diya", "Verma", "Diya Verma", classId, secB, "2", null, true),
            ]
        };

        var createHandler = new CreateFeeStructureCommandHandler(db, tc, admin, NullLogger<CreateFeeStructureCommandHandler>.Instance);
        var created = await createHandler.HandleAsync(new CreateFeeStructureCommand(
            yearId,
            classId,
            "Class 8",
            "April 2026",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            "school@sbi",
            [
                new FeeHeadItemDto("Tuition Fee", "Tuition", 3000m, true),
                new FeeHeadItemDto("Annual Charges", "Annual", 1500m, true),
                new FeeHeadItemDto("Extra-Curricular & Sports", "Sports", 500m, false),
            ]));

        created.IsSuccess.Should().BeTrue();
        created.Value.TotalAmount.Should().Be(5000m);
        created.Value.Items.Should().HaveCount(3);

        // Update items
        var updateHandler = new UpdateFeeStructureCommandHandler(db, tc, NullLogger<UpdateFeeStructureCommandHandler>.Instance);
        var updated = await updateHandler.HandleAsync(new UpdateFeeStructureCommand(
            created.Value.Id,
            "April 2026",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)),
            "school@sbi",
            true,
            [
                new FeeHeadItemDto("Tuition Fee", "Tuition", 3200m, true),
                new FeeHeadItemDto("Smart Class / Tech", "Technology", 400m, true),
            ]));

        updated.IsSuccess.Should().BeTrue();
        updated.Value.TotalAmount.Should().Be(3600m);
        updated.Value.Items.Should().HaveCount(2);

        // Publish to entire class (both sections)
        var publishClass = new GenerateInvoicesForClassCommandHandler(
            db, tc, admin, studentDir, NullLogger<GenerateInvoicesForClassCommandHandler>.Instance);
        var invoices = await publishClass.HandleAsync(new GenerateInvoicesForClassCommand(created.Value.Id, 100m));
        invoices.IsSuccess.Should().BeTrue();
        invoices.Value.Should().HaveCount(2);
        invoices.Value.All(i => i.NetAmount == 3500m).Should().BeTrue();

        // Deleting a structure that has invoices should soft-deactivate it
        var deleteHandler = new DeleteFeeStructureCommandHandler(db, tc, NullLogger<DeleteFeeStructureCommandHandler>.Instance);
        var deleted = await deleteHandler.HandleAsync(new DeleteFeeStructureCommand(created.Value.Id));
        deleted.IsSuccess.Should().BeTrue();
        var reloaded = await db.FeeStructures.FirstOrDefaultAsync(s => s.Id == created.Value.Id);
        reloaded.Should().NotBeNull();
        reloaded!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task ApplyOverdueLateFees_ShouldRespectGraceDaysAndCap()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var studentId = Guid.CreateVersion7();
        var classId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var yearId = Guid.CreateVersion7();
        var dueDate = new DateOnly(2026, 4, 10);

        var studentDir = new TestStudentDirectory
        {
            Students = [new StudentSummaryDto(studentId, "ADM-201", "Rohan", "Gupta", "Rohan Gupta", classId, sectionId, "1", null, true)]
        };

        var createStruct = new CreateFeeStructureCommandHandler(db, tc, admin, NullLogger<CreateFeeStructureCommandHandler>.Instance);
        var structRes = await createStruct.HandleAsync(new CreateFeeStructureCommand(
            yearId,
            classId,
            "Class 5",
            "Term 1",
            dueDate,
            "school@sbi",
            [new FeeHeadItemDto("Tuition Fee", "Tuition", 4000m)],
            LateFeeGraceDays: 5,
            LateFeeFlatAmount: 100m,
            LateFeePerDayAmount: 25m,
            LateFeeMaxAmount: 200m));
        structRes.IsSuccess.Should().BeTrue();

        var genInvoices = new GenerateInvoicesForSectionCommandHandler(
            db, tc, admin, studentDir, NullLogger<GenerateInvoicesForSectionCommandHandler>.Instance);
        var invRes = await genInvoices.HandleAsync(new GenerateInvoicesForSectionCommand(structRes.Value.Id, sectionId));
        invRes.IsSuccess.Should().BeTrue();

        var applyHandler = new ApplyOverdueLateFeesCommandHandler(db, tc, NullLogger<ApplyOverdueLateFeesCommandHandler>.Instance);

        // Within grace period (April 15 <= April 10 + 5) -> 0 late fee
        var withinGrace = await applyHandler.HandleAsync(new ApplyOverdueLateFeesCommand(new DateOnly(2026, 4, 15)));
        withinGrace.IsSuccess.Should().BeTrue();
        withinGrace.Value.UpdatedInvoices.Should().Be(0);

        // 2 days past grace (April 17) -> 100 + 2*25 = 150
        var afterGrace = await applyHandler.HandleAsync(new ApplyOverdueLateFeesCommand(new DateOnly(2026, 4, 17)));
        afterGrace.IsSuccess.Should().BeTrue();
        afterGrace.Value.UpdatedInvoices.Should().Be(1);
        afterGrace.Value.TotalLateFeeAdded.Should().Be(150m);

        // 10 days past grace (April 25) -> 100 + 10*25 = 350, capped at 200 (+50 delta)
        var capped = await applyHandler.HandleAsync(new ApplyOverdueLateFeesCommand(new DateOnly(2026, 4, 25)));
        capped.IsSuccess.Should().BeTrue();
        capped.Value.UpdatedInvoices.Should().Be(1);
        capped.Value.TotalLateFeeAdded.Should().Be(50m);

        var invoice = await db.FeeInvoices.FirstAsync(i => i.StudentId == studentId);
        invoice.LateFeeAmount.Should().Be(200m);
        invoice.NetAmount.Should().Be(4200m);
        invoice.Status.Should().Be(School.Fees.Domain.Enums.InvoiceStatus.Overdue);
    }

    [Fact]
    public async Task AdvanceFeeCredit_ShouldRecordAndApplyToInvoice()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var admin = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var outbox = new TestOutboxWriter();
        var studentId = Guid.CreateVersion7();
        var classId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var yearId = Guid.CreateVersion7();

        var studentDir = new TestStudentDirectory
        {
            Students = [new StudentSummaryDto(studentId, "ADM-301", "Meera", "Nair", "Meera Nair", classId, sectionId, "3", null, true)]
        };

        // Deposit 5000 advance
        var recordAdv = new RecordAdvanceFeeCommandHandler(db, tc, admin, studentDir, NullLogger<RecordAdvanceFeeCommandHandler>.Instance);
        var advRes = await recordAdv.HandleAsync(new RecordAdvanceFeeCommand(studentId, 5000m, "Cash", Notes: "Annual advance"));
        advRes.IsSuccess.Should().BeTrue();
        advRes.Value.Amount.Should().Be(5000m);

        // Create invoice of 3500
        var createInv = new CreateStudentInvoiceCommandHandler(db, tc, admin);
        var invRes = await createInv.HandleAsync(new CreateStudentInvoiceCommand(
            studentId, "Meera Nair", "ADM-301", "Class 6", "Term 1",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)), "school@sbi",
            [new FeeHeadItemDto("Tuition", "Tuition", 3500m)]));
        invRes.IsSuccess.Should().BeTrue();

        // Apply credit to invoice
        var applyCredit = new ApplyStudentCreditToInvoiceCommandHandler(db, tc, admin, outbox);
        var paidRes = await applyCredit.HandleAsync(new ApplyStudentCreditToInvoiceCommand(invRes.Value.Id));
        paidRes.IsSuccess.Should().BeTrue();
        paidRes.Value.Status.Should().Be("Paid");
        paidRes.Value.BalanceAmount.Should().Be(0m);
        paidRes.Value.Payments.Should().ContainSingle(p => p.Method == "AdvanceCredit" && p.Amount == 3500m);
        outbox.EnqueuedEvents.Should().ContainSingle(e => e.Event is FeePaymentSucceededEvent);

        // Remaining balance should be 1500
        var creditQuery = new GetStudentFeeCreditQueryHandler(db, tc);
        var summary = await creditQuery.HandleAsync(new GetStudentFeeCreditQuery(studentId));
        summary.IsSuccess.Should().BeTrue();
        summary.Value.AvailableBalance.Should().Be(1500m);
        summary.Value.Entries.Should().HaveCount(2);
    }

    [Fact]
    public async Task CashCounterSession_ShouldOpenTrackExpectedTotalsAndCloseWithVariance()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var cashier = new TestCurrentUser { TenantId = tenantId, Role = "Accountant" };
        var outbox = new TestOutboxWriter();
        var studentId = Guid.CreateVersion7();

        // Open counter session with 1000 opening float
        var openHandler = new OpenCashCounterSessionCommandHandler(db, tc, cashier);
        var openRes = await openHandler.HandleAsync(new OpenCashCounterSessionCommand(1000m, "Ramesh Clerk", "Morning shift"));
        openRes.IsSuccess.Should().BeTrue();
        openRes.Value.Status.Should().Be("Open");

        // Second open by same user should fail with Conflict
        var dupOpen = await openHandler.HandleAsync(new OpenCashCounterSessionCommand(500m));
        dupOpen.IsFailure.Should().BeTrue();

        // Create invoice & collect 2500 Cash
        var createInv = new CreateStudentInvoiceCommandHandler(db, tc, cashier);
        var invRes = await createInv.HandleAsync(new CreateStudentInvoiceCommand(
            studentId, "Kabir Das", "ADM-401", "Class 4", "Term 1",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)), "school@sbi",
            [new FeeHeadItemDto("Tuition", "Tuition", 2500m)]));
        invRes.IsSuccess.Should().BeTrue();

        var offlineHandler = new RecordOfflineFeePaymentCommandHandler(db, tc, cashier, outbox);
        var payRes = await offlineHandler.HandleAsync(new RecordOfflineFeePaymentCommand(invRes.Value.Id, 2500m, "Cash", null, "Paid at desk"));
        payRes.IsSuccess.Should().BeTrue();

        // Active session should show live expected cash = 2500
        var activeQuery = new GetActiveCashCounterSessionQueryHandler(db, tc, cashier);
        var activeRes = await activeQuery.HandleAsync(new GetActiveCashCounterSessionQuery());
        activeRes.IsSuccess.Should().BeTrue();
        activeRes.Value.Should().NotBeNull();
        activeRes.Value!.ExpectedCashAmount.Should().Be(2500m);

        // Close session with 3450 declared (1000 + 2500 = 3500 expected -> -50 variance)
        var closeHandler = new CloseCashCounterSessionCommandHandler(db, tc, cashier);
        var closeRes = await closeHandler.HandleAsync(new CloseCashCounterSessionCommand(openRes.Value.Id, 3450m, "Short by 50"));
        closeRes.IsSuccess.Should().BeTrue();
        closeRes.Value.Status.Should().Be("Closed");
        closeRes.Value.ExpectedCashAmount.Should().Be(2500m);
        closeRes.Value.VarianceAmount.Should().Be(-50m);
    }

    [Fact]
    public async Task DirectUpi_SubmitUtr_And_AccountantVerify_Approve_And_Reject_Works()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var adminUser = new TestCurrentUser { TenantId = tenantId, Role = "SchoolAdmin" };
        var parentUser = new TestCurrentUser { TenantId = tenantId, Role = "Parent", UserId = Guid.CreateVersion7() };
        var accountant = new TestCurrentUser { TenantId = tenantId, Role = "Accountant", UserId = Guid.CreateVersion7() };
        var outbox = new TestOutboxWriter();
        var studentId = Guid.CreateVersion7();

        // Open accountant counter session to verify online UPI approval does not inflate walk-in counter totals
        var openHandler = new OpenCashCounterSessionCommandHandler(db, tc, accountant);
        await openHandler.HandleAsync(new OpenCashCounterSessionCommand(500m, "Cashier A"));

        var createInv = new CreateStudentInvoiceCommandHandler(db, tc, adminUser);
        var invRes = await createInv.HandleAsync(new CreateStudentInvoiceCommand(
            studentId, "Ananya Sharma", "ADM-501", "Class 5", "Term 1",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), "school@sbi",
            [new FeeHeadItemDto("Tuition", "Tuition", 4000m)]));
        invRes.IsSuccess.Should().BeTrue();

        // Parent initiates UPI intent
        var initHandler = new InitiateUpiPaymentCommandHandler(
            db, tc, parentUser, new TestTenantService(), NullLogger<InitiateUpiPaymentCommandHandler>.Instance);
        var intentRes = await initHandler.HandleAsync(new InitiateUpiPaymentCommand(invRes.Value.Id));
        intentRes.IsSuccess.Should().BeTrue();

        // Parent submits UTR
        var submitHandler = new SubmitUpiUtrCommandHandler(
            db, tc, parentUser, NullLogger<SubmitUpiUtrCommandHandler>.Instance);
        var submitRes = await submitHandler.HandleAsync(new SubmitUpiUtrCommand(intentRes.Value.PaymentId, "432198765432", "Paid via GPay"));
        submitRes.IsSuccess.Should().BeTrue();
        submitRes.Value.Status.Should().Be("PendingVerification");
        submitRes.Value.ProviderTransactionId.Should().Be("432198765432");

        // Duplicate UTR on another intent must be rejected with Conflict
        var intent2 = await initHandler.HandleAsync(new InitiateUpiPaymentCommand(invRes.Value.Id));
        var dupUtr = await submitHandler.HandleAsync(new SubmitUpiUtrCommand(intent2.Value.PaymentId, "432198765432"));
        dupUtr.IsFailure.Should().BeTrue();
        dupUtr.Error.Code.Should().Be("DUPLICATE_UTR");

        // Accountant queries pending verification queue
        var pendingQuery = new GetPendingUpiVerificationsQueryHandler(db, tc);
        var pendingRes = await pendingQuery.HandleAsync(new GetPendingUpiVerificationsQuery());
        pendingRes.IsSuccess.Should().BeTrue();
        pendingRes.Value.Should().ContainSingle(x => x.PaymentId == intentRes.Value.PaymentId && x.UtrNumber == "432198765432");

        // Accountant approves first payment
        var verifyHandler = new VerifyUpiPaymentCommandHandler(
            db, tc, accountant, outbox, NullLogger<VerifyUpiPaymentCommandHandler>.Instance);
        var approveRes = await verifyHandler.HandleAsync(new VerifyUpiPaymentCommand(intentRes.Value.PaymentId, Approved: true));
        approveRes.IsSuccess.Should().BeTrue();
        approveRes.Value.Status.Should().Be("Paid");
        approveRes.Value.BalanceAmount.Should().Be(0m);
        outbox.EnqueuedEvents.Should().ContainSingle(e => e.Event is FeePaymentSucceededEvent);

        // Counter session ExpectedUpiAmount should remain 0 (online parent UPI is isolated from counter shift)
        var activeCounter = await new GetActiveCashCounterSessionQueryHandler(db, tc, accountant)
            .HandleAsync(new GetActiveCashCounterSessionQuery());
        activeCounter.Value!.ExpectedUpiAmount.Should().Be(0m);

        // Reject flow: submit UTR on second intent and reject it
        var inv2Res = await createInv.HandleAsync(new CreateStudentInvoiceCommand(
            studentId, "Ananya Sharma", "ADM-501", "Class 5", "Term 2",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)), "school@sbi",
            [new FeeHeadItemDto("Tuition", "Tuition", 4000m)]));
        var intent3 = await initHandler.HandleAsync(new InitiateUpiPaymentCommand(inv2Res.Value.Id));
        await submitHandler.HandleAsync(new SubmitUpiUtrCommand(intent3.Value.PaymentId, "998877665544"));

        var rejectRes = await verifyHandler.HandleAsync(new VerifyUpiPaymentCommand(
            intent3.Value.PaymentId, Approved: false, RejectionReason: "Not found in bank statement"));
        rejectRes.IsSuccess.Should().BeTrue();
        var rejectedPayment = rejectRes.Value.Payments.Single(p => p.Id == intent3.Value.PaymentId);
        rejectedPayment.Status.Should().Be("Failed");
        rejectedPayment.RejectionReason.Should().Be("Not found in bank statement");
        rejectedPayment.ProviderTransactionId.Should().BeNull();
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
        public Task<List<StudentSummaryDto>> GetStudentsByClassAsync(Guid tenantId, Guid classRoomId, CancellationToken ct = default) =>
            Task.FromResult(Students.Where(s => s.ClassRoomId == classRoomId).ToList());
        public Task<int> GetActiveStudentCountAsync(Guid tenantId, CancellationToken ct = default) => Task.FromResult(Students.Count);
        public Task<int> GetActiveStaffCountAsync(Guid tenantId, CancellationToken ct = default) => Task.FromResult(5);
    }

    private sealed class TestTenantService : ITenantService
    {
        public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken ct = default) => Task.FromResult(true);
        public Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken ct = default) =>
            Task.FromResult<SchoolDto?>(new SchoolDto(tenantId, "Delhi Public School", "DPS001", "CBSE", "Asia/Kolkata", ["en", "hi"], "Active", null, 1000, "admin@dps.edu", "+919876543210", DateTimeOffset.UtcNow));
        public Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken ct = default) => Task.FromResult(new List<SchoolDto>());
        public Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, CancellationToken ct = default) => Task.FromResult(true);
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
