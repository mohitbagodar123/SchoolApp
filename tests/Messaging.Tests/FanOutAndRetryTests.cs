using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Messaging.Application.Commands;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.Messaging.Infrastructure.Services;
using School.Records.Contracts.DTOs;
using Xunit;

namespace School.Messaging.Tests;

public class FanOutAndRetryTests
{
    [Fact]
    public async Task SendNotification_FansOutToAudienceWithDeduplication()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();
        var currentUser = new TestCurrentUser { TenantId = tenantId, Role = "Teacher" };
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();
        var tokenRegistry = new TestDeviceTokenRegistry();

        var sectionId = Guid.CreateVersion7();
        var student1Id = Guid.CreateVersion7();
        var student2Id = Guid.CreateVersion7();
        var guardian1Id = Guid.CreateVersion7();
        var guardian2Id = Guid.CreateVersion7();

        studentDirectory.Students.AddRange([
            new StudentSummaryDto(student1Id, "DPS-101", "Aarav", "Sharma", "Aarav Sharma", Guid.NewGuid(), sectionId, "1", null, true),
            new StudentSummaryDto(student2Id, "DPS-102", "Diya", "Patel", "Diya Patel", Guid.NewGuid(), sectionId, "2", null, true)
        ]);

        guardianLinks.StudentGuardians[student1Id] = [
            new GuardianLinkDto(guardian1Id, "Rajesh Sharma", "+919800011122", "Father", true, true)
        ];
        guardianLinks.StudentGuardians[student2Id] = [
            new GuardianLinkDto(guardian2Id, "Bhavin Patel", "+919800022233", "Father", true, true)
        ];

        tokenRegistry.Tokens[guardian1Id] = "token_aarav_father";
        tokenRegistry.Tokens[guardian2Id] = "token_diya_father";

        var audienceResolver = new AudienceResolver(studentDirectory, guardianLinks, tokenRegistry);
        var handler = new SendNotificationCommandHandler(
            db,
            tenantContext,
            currentUser,
            audienceResolver,
            NullLogger<SendNotificationCommandHandler>.Instance);

        var command = new SendNotificationCommand(
            "Sports Day Next Week",
            "Annual sports day is scheduled for next Friday.",
            "Announcement",
            "Default",
            "Section",
            TargetId: sectionId);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalRecipients.Should().Be(2);

        var deliveries = await db.Deliveries.Where(d => d.NotificationId == result.Value.Id).ToListAsync();
        deliveries.Should().HaveCount(2);
        deliveries.All(d => d.Status == DeliveryStatus.Queued).Should().BeTrue();
        deliveries.All(d => d.Channel == DeliveryChannel.Push).Should().BeTrue();
    }

    [Fact]
    public async Task DispatchDeliveries_FCMUnregistered_InvalidatesTokenAndFallsBackToSms()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var pushGateway = new TestPushGateway();
        var smsGateway = new TestSmsGateway();
        var tokenRegistry = new TestDeviceTokenRegistry();
        var studentDirectory = new TestStudentDirectory();
        var guardianLinks = new TestGuardianLinks();

        var studentId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();
        var unregisteredToken = "unregistered:device_token_xyz";

        tokenRegistry.Tokens[guardianId] = unregisteredToken;
        guardianLinks.StudentGuardians[studentId] = [
            new GuardianLinkDto(guardianId, "Sunil Gupta", "+919877788899", "Father", true, true)
        ];

        var notification = Notification.Create(
            tenantId,
            Guid.Empty,
            "System",
            NotificationType.AbsenceAlert,
            NotificationPriority.Critical,
            "Absence Alert",
            "Student absent",
            AudienceType.Student,
            targetId: studentId);
        db.Notifications.Add(notification);

        var delivery = Delivery.Create(
            tenantId,
            notification.Id,
            guardianId,
            "Guardian",
            DeliveryChannel.Push,
            unregisteredToken,
            "en",
            "dedupe_unreg_test");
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

        await handler.HandleAsync(new DispatchDeliveriesCommand(), CancellationToken.None);

        // COM-010: Token removed from registry
        tokenRegistry.InvalidatedTokens.Should().Contain(unregisteredToken);

        // Original push delivery marked failed with UNREGISTERED
        var failedPush = await db.Deliveries.FirstAsync(d => d.Id == delivery.Id);
        failedPush.Status.Should().Be(DeliveryStatus.Failed);
        failedPush.ErrorCode.Should().Be("UNREGISTERED");

        // Immediate SMS fallback queued
        var smsFallback = await db.Deliveries.FirstOrDefaultAsync(d => d.Channel == DeliveryChannel.Sms && d.RecipientId == guardianId);
        smsFallback.Should().NotBeNull();
        smsFallback!.Destination.Should().Be("+919877788899");
        smsFallback.Status.Should().Be(DeliveryStatus.Queued);
    }

    [Fact]
    public void Delivery_ExponentialBackoff_TransitionsToDeadOnFifthFailure()
    {
        var tenantId = Guid.CreateVersion7();
        var notifId = Guid.CreateVersion7();
        var recipientId = Guid.CreateVersion7();

        var delivery = Delivery.Create(
            tenantId, notifId, recipientId, "Guardian",
            DeliveryChannel.Push, "device_token_abc", "en", "backoff_test");

        var now = DateTimeOffset.UtcNow;

        // 1st failure: backoff 30s
        delivery.RecordFailure("ERR1", "Err", now);
        delivery.Status.Should().Be(DeliveryStatus.Failed);
        delivery.AttemptCount.Should().Be(1);
        delivery.NextAttemptAt.Should().BeCloseTo(now.AddSeconds(30), TimeSpan.FromSeconds(1));

        // 2nd failure: backoff 2m
        delivery.RecordFailure("ERR2", "Err", now);
        delivery.Status.Should().Be(DeliveryStatus.Failed);
        delivery.AttemptCount.Should().Be(2);
        delivery.NextAttemptAt.Should().BeCloseTo(now.AddMinutes(2), TimeSpan.FromSeconds(1));

        // 3rd failure: backoff 10m
        delivery.RecordFailure("ERR3", "Err", now);
        delivery.Status.Should().Be(DeliveryStatus.Failed);
        delivery.AttemptCount.Should().Be(3);
        delivery.NextAttemptAt.Should().BeCloseTo(now.AddMinutes(10), TimeSpan.FromSeconds(1));

        // 4th failure: backoff 30m
        delivery.RecordFailure("ERR4", "Err", now);
        delivery.Status.Should().Be(DeliveryStatus.Failed);
        delivery.AttemptCount.Should().Be(4);
        delivery.NextAttemptAt.Should().BeCloseTo(now.AddMinutes(30), TimeSpan.FromSeconds(1));

        // 5th failure: COM-009 transitions to Dead
        delivery.RecordFailure("ERR5", "Err", now);
        delivery.Status.Should().Be(DeliveryStatus.Dead);
        delivery.AttemptCount.Should().Be(5);
        delivery.NextAttemptAt.Should().BeNull();
    }

    [Fact]
    public async Task DeliveryAckAndRead_UpdatesTimestamps()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();

        var delivery = Delivery.Create(
            tenantId, Guid.CreateVersion7(), Guid.CreateVersion7(),
            "Guardian", DeliveryChannel.Push, "token123", "en", "ack_read_test");
        delivery.MarkDispatched("fcm-msg-1", DateTimeOffset.UtcNow);
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        var ackHandler = new AcknowledgeDeliveryCommandHandler(db, tenantContext);
        var ackResult = await ackHandler.HandleAsync(new AcknowledgeDeliveryCommand(delivery.Id), CancellationToken.None);

        ackResult.IsSuccess.Should().BeTrue();
        var delivered = await db.Deliveries.FirstAsync(d => d.Id == delivery.Id);
        delivered.Status.Should().Be(DeliveryStatus.Delivered);
        delivered.DeliveredAt.Should().NotBeNull();

        // Mark read
        var readHandler = new ReadNotificationCommandHandler(db, tenantContext);
        var readResult = await readHandler.HandleAsync(new ReadNotificationCommand(delivery.Id), CancellationToken.None);

        readResult.IsSuccess.Should().BeTrue();
        var read = await db.Deliveries.FirstAsync(d => d.Id == delivery.Id);
        read.Status.Should().Be(DeliveryStatus.Read);
        read.ReadAt.Should().NotBeNull();
    }

    [Fact]
    public async Task SubmitDeliveryAction_RecordsParentResponse()
    {
        var (db, tenantId, tenantContext) = TestContextFactory.CreateInMemory();

        var delivery = Delivery.Create(
            tenantId, Guid.CreateVersion7(), Guid.CreateVersion7(),
            "Guardian", DeliveryChannel.Push, "token123", "en", "action_test");
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        var handler = new SubmitDeliveryActionCommandHandler(db, tenantContext);
        var result = await handler.HandleAsync(new SubmitDeliveryActionCommand(delivery.Id, "Yes"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var updated = await db.Deliveries.FirstAsync(d => d.Id == delivery.Id);
        updated.ActionResponse.Should().Be("Yes");
        updated.ActionResponseAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessSmsFallback_UnacknowledgedPushAfter3Minutes_CreatesSmsDelivery()
    {
        var (db, tenantId, _) = TestContextFactory.CreateInMemory();
        var settingsService = new TestSchoolSettingsService { SmsFallbackEnabled = true };
        var guardianLinks = new TestGuardianLinks();

        var studentId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();

        guardianLinks.StudentGuardians[studentId] = [
            new GuardianLinkDto(guardianId, "Naveen Kumar", "+919866677788", "Father", true, true)
        ];

        var notification = Notification.Create(
            tenantId,
            Guid.Empty,
            "System",
            NotificationType.AbsenceAlert,
            NotificationPriority.Critical,
            "Absence Alert",
            "Student absent",
            AudienceType.Student,
            targetId: studentId);
        db.Notifications.Add(notification);

        // Push delivery dispatched 4 minutes ago without delivery ack
        var pushDelivery = Delivery.Create(
            tenantId,
            notification.Id,
            guardianId,
            "Guardian",
            DeliveryChannel.Push,
            "token_no_ack",
            "en",
            "dedupe_fallback_3min");
        pushDelivery.MarkDispatched("fcm-msg-old", DateTimeOffset.UtcNow.AddMinutes(-4));
        db.Deliveries.Add(pushDelivery);
        await db.SaveChangesAsync();

        var handler = new ProcessSmsFallbackCommandHandler(
            db,
            settingsService,
            guardianLinks,
            NullLogger<ProcessSmsFallbackCommandHandler>.Instance);

        var result = await handler.HandleAsync(new ProcessSmsFallbackCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(1);

        // ATT-012: Fallback SMS delivery created
        var fallbackSms = await db.Deliveries.FirstOrDefaultAsync(
            d => d.Channel == DeliveryChannel.Sms && d.RecipientId == guardianId);
        fallbackSms.Should().NotBeNull();
        fallbackSms!.Destination.Should().Be("+919866677788");
        fallbackSms.Status.Should().Be(DeliveryStatus.Queued);
    }

    [Fact]
    public async Task DispatchDeliveries_WhenTenantContextIsNull_ShouldNotThrowNullableException()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<School.Messaging.Infrastructure.Persistence.MessagingDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        var tenantContext = new School.SharedKernel.MultiTenancy.TenantContext(); // TenantId == null
        await using var db = new School.Messaging.Infrastructure.Persistence.MessagingDbContext(options, tenantContext);

        var handler = new DispatchDeliveriesCommandHandler(
            db,
            new TestPushGateway(),
            new TestSmsGateway(),
            new TestDeviceTokenRegistry(),
            new TestStudentDirectory(),
            new TestGuardianLinks(),
            NullLogger<DispatchDeliveriesCommandHandler>.Instance);

        var result = await handler.HandleAsync(new DispatchDeliveriesCommand(50), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(0);
    }
}
