using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Messaging.Application.Commands;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.Messaging.Infrastructure.Services;
using Xunit;

namespace School.Messaging.Tests;

public class SmsBudgetAndDltTests
{
    [Fact]
    public async Task SmsLedger_BulkCircular_BlockedWhenNonReservedCreditsExhausted()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var pushGateway = new TestPushGateway();
        var smsGateway = new TestSmsGateway();
        var tokenRegistry = new TestDeviceTokenRegistry();
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();

        var yearMonth = DateTimeOffset.UtcNow.ToString("yyyy-MM");

        // Cap is 1,000, reserved is 200. Non-reserved pool is 800.
        var ledger = SmsLedger.Create(tenantId, yearMonth, creditsCap: 1000, reservedAllowance: 200);
        // Exhaust non-reserved pool (consume 800)
        for (int i = 0; i < 800; i++)
        {
            ledger.TryConsume(1, isReservedPriority: false);
        }
        db.SmsLedgers.Add(ledger);

        // Create a Bulk circular notification
        var notification = Notification.Create(
            tenantId,
            Guid.NewGuid(),
            "SchoolAdmin",
            NotificationType.Announcement,
            NotificationPriority.Bulk,
            "School Picnic",
            "Picnic on Friday",
            AudienceType.Individual);
        db.Notifications.Add(notification);

        var delivery = Delivery.Create(
            tenantId,
            notification.Id,
            Guid.NewGuid(),
            "Guardian",
            DeliveryChannel.Sms,
            "+919876500001",
            "en",
            "bulk_sms_picnic");
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        var handler = new DispatchDeliveriesCommandHandler(
            db,
            pushGateway,
            smsGateway,
            tokenRegistry,
            studentDirectory,
            guardianLinks,
            NullLogger<DispatchDeliveriesCommandHandler>.Instance);

        var result = await handler.HandleAsync(new DispatchDeliveriesCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(0); // 0 dispatched

        // COM-008: Blocked with SMS_CAP_REACHED
        var savedDelivery = await db.Deliveries.FirstAsync(d => d.Id == delivery.Id);
        savedDelivery.Status.Should().Be(DeliveryStatus.Failed);
        savedDelivery.ErrorCode.Should().Be("SMS_CAP_REACHED");
    }

    [Fact]
    public async Task SmsLedger_CriticalAbsenceAlert_AllowedEvenInReservedZone()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var pushGateway = new TestPushGateway();
        var smsGateway = new TestSmsGateway();
        var tokenRegistry = new TestDeviceTokenRegistry();
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();

        var yearMonth = DateTimeOffset.UtcNow.ToString("yyyy-MM");

        // Cap is 1,000, reserved is 200. Non-reserved pool is 800.
        var ledger = SmsLedger.Create(tenantId, yearMonth, creditsCap: 1000, reservedAllowance: 200);
        // Set usage to 850 (inside reserved zone)
        for (int i = 0; i < 850; i++)
        {
            ledger.TryConsume(1, isReservedPriority: true);
        }
        db.SmsLedgers.Add(ledger);

        // Create a Critical absence alert
        var notification = Notification.Create(
            tenantId,
            Guid.Empty,
            "System",
            NotificationType.AbsenceAlert,
            NotificationPriority.Critical,
            "Absence Alert",
            "Your child is absent today.",
            AudienceType.Individual);
        db.Notifications.Add(notification);

        var delivery = Delivery.Create(
            tenantId,
            notification.Id,
            Guid.NewGuid(),
            "Guardian",
            DeliveryChannel.Sms,
            "+919876500002",
            "en",
            "critical_absence_sms");
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        var handler = new DispatchDeliveriesCommandHandler(
            db,
            pushGateway,
            smsGateway,
            tokenRegistry,
            studentDirectory,
            guardianLinks,
            NullLogger<DispatchDeliveriesCommandHandler>.Instance);

        var result = await handler.HandleAsync(new DispatchDeliveriesCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(1); // Dispatched from reserved allowance

        smsGateway.SentSms.Should().HaveCount(1);
        smsGateway.SentSms[0].Dest.Should().Be("+919876500002");

        var updatedLedger = await db.SmsLedgers.FirstAsync(l => l.TenantId == tenantId && l.YearMonth == yearMonth);
        updatedLedger.CreditsUsed.Should().Be(851);
    }

    [Fact]
    public async Task DltCompliantSmsGateway_RejectsMissingDltParameters()
    {
        var gateway = new DltCompliantSmsGateway(NullLogger<DltCompliantSmsGateway>.Instance);

        // Missing template ID
        var resultMissingTmpl = await gateway.SendSmsAsync(
            Guid.NewGuid(),
            "+919876543210",
            dltTemplateId: "",
            dltPrincipalEntityId: "1101456789012345001",
            dltHeaderId: "VDYALA",
            messageText: "Hello");

        resultMissingTmpl.Success.Should().BeFalse();
        resultMissingTmpl.ErrorCode.Should().Be("DLT_TEMPLATE_MISSING");

        // Missing Principal Entity ID
        var resultMissingPe = await gateway.SendSmsAsync(
            Guid.NewGuid(),
            "+919876543210",
            dltTemplateId: "1107161829304958001",
            dltPrincipalEntityId: "",
            dltHeaderId: "VDYALA",
            messageText: "Hello");

        resultMissingPe.Success.Should().BeFalse();
        resultMissingPe.ErrorCode.Should().Be("DLT_PE_MISSING");

        // Missing Header ID
        var resultMissingHeader = await gateway.SendSmsAsync(
            Guid.NewGuid(),
            "+919876543210",
            dltTemplateId: "1107161829304958001",
            dltPrincipalEntityId: "1101456789012345001",
            dltHeaderId: "",
            messageText: "Hello");

        resultMissingHeader.Success.Should().BeFalse();
        resultMissingHeader.ErrorCode.Should().Be("DLT_HEADER_MISSING");
    }

    [Fact]
    public void SmsLedger_CalculatesWarningThresholdAt80Percent()
    {
        var ledger = SmsLedger.Create(Guid.NewGuid(), "2026-10", creditsCap: 1000, reservedAllowance: 200);

        ledger.UsagePercentage.Should().Be(0);
        ledger.IsAtOrAbove80Percent.Should().BeFalse();

        // Consume 799 credits
        for (int i = 0; i < 799; i++)
        {
            ledger.TryConsume(1, isReservedPriority: false);
        }
        ledger.IsAtOrAbove80Percent.Should().BeFalse();

        // Consume 1 more credit -> 800 (80.0%)
        ledger.TryConsume(1, isReservedPriority: false);
        ledger.IsAtOrAbove80Percent.Should().BeTrue();
        ledger.UsagePercentage.Should().Be(80.0);
    }
}
