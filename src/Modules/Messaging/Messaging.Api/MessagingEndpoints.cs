using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using School.Messaging.Application.Commands;
using School.Messaging.Application.Queries;
using School.Messaging.Contracts.DTOs;
using School.SharedKernel.CQRS;

namespace School.Messaging.Api;

public static class MessagingEndpoints
{
    public static IEndpointRouteBuilder MapMessagingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup("/api/v1")
            .WithTags("Messaging")
            .RequireAuthorization();

        // Notifications
        group.MapPost("/notifications", async (
            SendNotificationRequestDto request,
            ICommandHandler<SendNotificationCommand, NotificationDto> handler,
            CancellationToken ct) =>
        {
            var command = new SendNotificationCommand(
                request.Title,
                request.Body,
                request.Type,
                request.Priority,
                request.AudienceType,
                request.TargetId,
                request.RecipientIds,
                request.ScheduledAt,
                request.RequiresAction,
                request.Attachments,
                request.TargetRoute,
                request.Metadata,
                request.TargetRole);

            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/notifications/{result.Value.Id}", result.Value)
                : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Description });
        })
        .RequireAuthorization("perm:messages.send.section")
        .WithName("SendNotification");

        group.MapGet("/notifications/{id:guid}/stats", async (
            Guid id,
            IQueryHandler<GetNotificationStatsQuery, NotificationStatsDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetNotificationStatsQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.NotFound(new { error = result.Error.Code, message = result.Error.Description });
        })
        .RequireAuthorization("perm:messages.stats")
        .WithName("GetNotificationStats");

        // Inbox
        group.MapGet("/inbox", async (
            int? page,
            int? pageSize,
            IQueryHandler<GetInboxQuery, List<InboxItemDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetInboxQuery(page ?? 1, pageSize ?? 50), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Description });
        })
        .WithName("GetInbox");

        group.MapGet("/inbox/unread-count", async (
            IQueryHandler<GetUnreadCountQuery, UnreadCountDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetUnreadCountQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Description });
        })
        .WithName("GetUnreadNotificationCount");

        group.MapPost("/inbox/read-all", async (
            ICommandHandler<MarkAllNotificationsReadCommand, int> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new MarkAllNotificationsReadCommand(), ct);
            return result.IsSuccess
                ? Results.Ok(new { markedRead = result.Value })
                : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Description });
        })
        .WithName("MarkAllNotificationsRead");

        // Delivery Tracking
        group.MapPost("/deliveries/{id:guid}/ack", async (
            Guid id,
            AcknowledgeDeliveryRequestDto? request,
            ICommandHandler<AcknowledgeDeliveryCommand, bool> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new AcknowledgeDeliveryCommand(id, request?.Timestamp), ct);
            return result.IsSuccess
                ? Results.Ok(new { acknowledged = true })
                : Results.NotFound(new { error = result.Error.Code, message = result.Error.Description });
        })
        .WithName("AcknowledgeDelivery");

        group.MapPost("/notifications/{id:guid}/read", async (
            Guid id,
            ICommandHandler<ReadNotificationCommand, bool> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new ReadNotificationCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(new { read = true })
                : Results.NotFound(new { error = result.Error.Code, message = result.Error.Description });
        })
        .WithName("ReadNotification");

        group.MapPost("/deliveries/{id:guid}/action", async (
            Guid id,
            SubmitActionRequestDto request,
            ICommandHandler<SubmitDeliveryActionCommand, bool> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new SubmitDeliveryActionCommand(id, request.Response), ct);
            return result.IsSuccess
                ? Results.Ok(new { responseRecorded = true })
                : Results.NotFound(new { error = result.Error.Code, message = result.Error.Description });
        })
        .WithName("SubmitDeliveryAction");

        // SMS Usage
        group.MapGet("/sms/usage", async (
            string? yearMonth,
            IQueryHandler<GetSmsUsageQuery, SmsUsageDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetSmsUsageQuery(yearMonth), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.BadRequest(new { error = result.Error.Code, message = result.Error.Description });
        })
        .RequireAuthorization("perm:messages.stats")
        .WithName("GetSmsUsage");

        // SMS DLR Webhook (authenticated via HMAC-SHA256 provider signature)
        group.MapPost("/webhooks/sms/dlr", async (
            DlrWebhookPayloadDto payload,
            HttpRequest httpRequest,
            IConfiguration configuration,
            ICommandHandler<ProcessSmsDlrCommand, bool> dlrHandler,
            CancellationToken ct) =>
        {
            var secret = configuration["Messaging:DlrWebhookSecret"];
            if (string.IsNullOrWhiteSpace(secret))
            {
                return Results.Problem("SMS DLR webhook secret is not configured.", statusCode: StatusCodes.Status500InternalServerError);
            }

            var providedSig = httpRequest.Headers["X-Sms-Signature"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(providedSig))
            {
                return Results.Unauthorized();
            }

            var canonical = $"{payload.ProviderMessageId}|{payload.Status}|{payload.ErrorCode}";
            var expectedHex = Convert.ToHexString(HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(secret),
                Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
            if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedHex),
                Encoding.UTF8.GetBytes(providedSig.Trim().ToLowerInvariant())))
            {
                return Results.Unauthorized();
            }

            var result = await dlrHandler.HandleAsync(
                new ProcessSmsDlrCommand(payload.ProviderMessageId, payload.Status, payload.ErrorCode, payload.DeliveredAt),
                ct);

            return result.IsSuccess
                ? Results.Ok(new { received = true, updated = true })
                : Results.NotFound(new { error = result.Error.Code, message = result.Error.Description });
        })
        .AllowAnonymous()
        .WithName("SmsDlrWebhook");

        return endpoints;
    }
}
