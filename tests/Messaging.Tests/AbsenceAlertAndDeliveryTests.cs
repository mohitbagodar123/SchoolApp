using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Messaging.Application.Commands;
using School.Messaging.Domain.Enums;
using School.Messaging.Infrastructure.Services;
using School.Records.Contracts.DTOs;
using Xunit;

namespace School.Messaging.Tests;

public class AbsenceAlertAndDeliveryTests
{
    [Fact]
    public async Task AbsenceAlert_WithDeviceToken_DispatchesPushImmediately()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();
        var tokenRegistry = new TestDeviceTokenRegistry();
        var tenantService = new TestTenantService();
        var templateRenderer = new TemplateRenderer();
        var pushGateway = new TestPushGateway();
        var smsGateway = new TestSmsGateway();

        var studentId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();
        var deviceToken = "fcm_test_token_12345";

        studentDirectory.Students.Add(new StudentSummaryDto(
            studentId, "DPS-001", "Aarav", "Sharma", "Aarav Sharma",
            Guid.NewGuid(), Guid.NewGuid(), "1", null, true));

        guardianLinks.StudentGuardians[studentId] = [
            new GuardianLinkDto(guardianId, "Rajesh Sharma", "+919876543210", "Father", true, true)
        ];

        tokenRegistry.Tokens[guardianId] = deviceToken;

        var alertHandler = new ProcessAbsenceAlertCommandHandler(
            db,
            studentDirectory,
            guardianLinks,
            tokenRegistry,
            tenantService,
            templateRenderer,
            NullLogger<ProcessAbsenceAlertCommandHandler>.Instance);

        var alertResult = await alertHandler.HandleAsync(new ProcessAbsenceAlertCommand(
            tenantId,
            studentId,
            DateOnly.FromDateTime(DateTime.Today),
            Period: 1), CancellationToken.None);

        alertResult.IsSuccess.Should().BeTrue();

        var queuedDelivery = await db.Deliveries.FirstOrDefaultAsync(d => d.RecipientId == guardianId);
        queuedDelivery.Should().NotBeNull();
        queuedDelivery!.Channel.Should().Be(DeliveryChannel.Push);
        queuedDelivery.Destination.Should().Be(deviceToken);
        queuedDelivery.Status.Should().Be(DeliveryStatus.Queued);

        // Run Dispatcher
        var dispatchHandler = new DispatchDeliveriesCommandHandler(
            db,
            pushGateway,
            smsGateway,
            tokenRegistry,
            studentDirectory,
            guardianLinks,
            NullLogger<DispatchDeliveriesCommandHandler>.Instance);

        var dispatchResult = await dispatchHandler.HandleAsync(new DispatchDeliveriesCommand(), CancellationToken.None);

        dispatchResult.IsSuccess.Should().BeTrue();
        dispatchResult.Value.Should().Be(1);

        pushGateway.SentPushes.Should().HaveCount(1);
        pushGateway.SentPushes[0].Token.Should().Be(deviceToken);
        pushGateway.SentPushes[0].Title.Should().Be("Absence Alert");

        var dispatchedDelivery = await db.Deliveries.FirstAsync(d => d.RecipientId == guardianId);
        dispatchedDelivery.Status.Should().Be(DeliveryStatus.Dispatched);
        dispatchedDelivery.SentAt.Should().NotBeNull();
        dispatchedDelivery.ProviderMessageId.Should().StartWith("fcm-");
    }

    [Fact]
    public async Task AbsenceAlert_WithoutDeviceToken_FallsBackToSmsImmediately()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();
        var tokenRegistry = new TestDeviceTokenRegistry();
        var tenantService = new TestTenantService();
        var templateRenderer = new TemplateRenderer();
        var pushGateway = new TestPushGateway();
        var smsGateway = new TestSmsGateway();

        var studentId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();

        studentDirectory.Students.Add(new StudentSummaryDto(
            studentId, "DPS-002", "Pooja", "Verma", "Pooja Verma",
            Guid.NewGuid(), Guid.NewGuid(), "2", null, true));

        // Guardian has mobile but NO app token
        guardianLinks.StudentGuardians[studentId] = [
            new GuardianLinkDto(guardianId, "Suresh Verma", "+919811122233", "Father", true, true)
        ];

        var alertHandler = new ProcessAbsenceAlertCommandHandler(
            db,
            studentDirectory,
            guardianLinks,
            tokenRegistry,
            tenantService,
            templateRenderer,
            NullLogger<ProcessAbsenceAlertCommandHandler>.Instance);

        var alertResult = await alertHandler.HandleAsync(new ProcessAbsenceAlertCommand(
            tenantId,
            studentId,
            DateOnly.FromDateTime(DateTime.Today),
            Period: 1), CancellationToken.None);

        alertResult.IsSuccess.Should().BeTrue();

        var queuedDelivery = await db.Deliveries.FirstOrDefaultAsync(d => d.RecipientId == guardianId);
        queuedDelivery.Should().NotBeNull();
        // ATT-012: Goes directly to SMS
        queuedDelivery!.Channel.Should().Be(DeliveryChannel.Sms);
        queuedDelivery.Destination.Should().Be("+919811122233");

        // Run Dispatcher
        var dispatchHandler = new DispatchDeliveriesCommandHandler(
            db,
            pushGateway,
            smsGateway,
            tokenRegistry,
            studentDirectory,
            guardianLinks,
            NullLogger<DispatchDeliveriesCommandHandler>.Instance);

        var dispatchResult = await dispatchHandler.HandleAsync(new DispatchDeliveriesCommand(), CancellationToken.None);

        dispatchResult.IsSuccess.Should().BeTrue();
        dispatchResult.Value.Should().Be(1);

        smsGateway.SentSms.Should().HaveCount(1);
        smsGateway.SentSms[0].Dest.Should().Be("+919811122233");

        var dispatchedDelivery = await db.Deliveries.FirstAsync(d => d.RecipientId == guardianId);
        dispatchedDelivery.Status.Should().Be(DeliveryStatus.Dispatched);
        dispatchedDelivery.ProviderMessageId.Should().StartWith("SMS-");
    }

    [Fact]
    public async Task AbsenceAlert_DuplicateSync_IsDeduplicated()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();
        var tokenRegistry = new TestDeviceTokenRegistry();
        var tenantService = new TestTenantService();
        var templateRenderer = new TemplateRenderer();

        var studentId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();

        studentDirectory.Students.Add(new StudentSummaryDto(
            studentId, "DPS-003", "Karan", "Mehta", "Karan Mehta",
            Guid.NewGuid(), Guid.NewGuid(), "3", null, true));

        guardianLinks.StudentGuardians[studentId] = [
            new GuardianLinkDto(guardianId, "Anil Mehta", "+919822233344", "Father", true, true)
        ];

        var alertHandler = new ProcessAbsenceAlertCommandHandler(
            db,
            studentDirectory,
            guardianLinks,
            tokenRegistry,
            tenantService,
            templateRenderer,
            NullLogger<ProcessAbsenceAlertCommandHandler>.Instance);

        var date = DateOnly.FromDateTime(DateTime.Today);

        // First call
        var result1 = await alertHandler.HandleAsync(new ProcessAbsenceAlertCommand(tenantId, studentId, date, 1), CancellationToken.None);
        result1.IsSuccess.Should().BeTrue();

        var initialCount = await db.Deliveries.CountAsync();
        initialCount.Should().Be(1);

        // Duplicate sync retry (same student, date, period)
        var result2 = await alertHandler.HandleAsync(new ProcessAbsenceAlertCommand(tenantId, studentId, date, 1), CancellationToken.None);
        result2.IsSuccess.Should().BeTrue();

        // ATT-013: Count should remain 1
        var finalCount = await db.Deliveries.CountAsync();
        finalCount.Should().Be(1);
    }

    [Fact]
    public async Task AbsenceCorrection_EmitsCorrectionNotice()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();
        var tokenRegistry = new TestDeviceTokenRegistry();
        var tenantService = new TestTenantService();
        var templateRenderer = new TemplateRenderer();

        var studentId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();

        studentDirectory.Students.Add(new StudentSummaryDto(
            studentId, "DPS-004", "Rohan", "Kapoor", "Rohan Kapoor",
            Guid.NewGuid(), Guid.NewGuid(), "4", null, true));

        guardianLinks.StudentGuardians[studentId] = [
            new GuardianLinkDto(guardianId, "Vikram Kapoor", "+919833344455", "Father", true, true)
        ];

        var correctionHandler = new ProcessAbsenceCorrectionCommandHandler(
            db,
            studentDirectory,
            guardianLinks,
            tokenRegistry,
            tenantService,
            templateRenderer);

        var result = await correctionHandler.HandleAsync(new ProcessAbsenceCorrectionCommand(
            tenantId,
            studentId,
            DateOnly.FromDateTime(DateTime.Today),
            Period: 1), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();

        var delivery = await db.Deliveries.Include(d => d.Notification).FirstOrDefaultAsync(d => d.RecipientId == guardianId);
        delivery.Should().NotBeNull();
        delivery!.Notification.Type.Should().Be(NotificationType.AbsenceCorrection);
        delivery.Notification.Body.Should().Contain("Present");
    }

    [Fact]
    public async Task MarksPublished_ContainsNoMarksOrGradesInNotification()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();
        var tokenRegistry = new TestDeviceTokenRegistry();

        var sectionId = Guid.CreateVersion7();
        var examId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();

        studentDirectory.Students.Add(new StudentSummaryDto(
            studentId, "DPS-005", "Simran", "Kaur", "Simran Kaur",
            Guid.NewGuid(), sectionId, "5", null, true));

        guardianLinks.StudentGuardians[studentId] = [
            new GuardianLinkDto(guardianId, "Harpreet Kaur", "+919844455566", "Mother", true, true)
        ];

        var handler = new ProcessMarksPublishedCommandHandler(
            db,
            studentDirectory,
            guardianLinks,
            tokenRegistry);

        var result = await handler.HandleAsync(new ProcessMarksPublishedCommand(
            tenantId,
            examId,
            sectionId,
            Guid.CreateVersion7()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();

        var delivery = await db.Deliveries.Include(d => d.Notification).FirstOrDefaultAsync(d => d.RecipientId == guardianId);
        delivery.Should().NotBeNull();
        delivery!.Notification.Type.Should().Be(NotificationType.MarksPublished);

        // ACA-009: Text contains NO marks or grades in the notification
        delivery.Notification.Body.Should().NotContain("A1");
        delivery.Notification.Body.Should().NotContain("marks");
        delivery.Notification.Body.Should().NotContain("%");
        delivery.Notification.Body.Should().Contain("published");
    }
}
