using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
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

        endpoints.MapConcernEndpoints();

        return endpoints;
    }
}
