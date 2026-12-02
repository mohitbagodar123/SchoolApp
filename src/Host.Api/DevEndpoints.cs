using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using School.Fees.Application.Commands;
using School.Fees.Domain.Entities;
using School.Host.Api.Seeding;
using School.Identity.Contracts;
using School.Messaging.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

namespace School.Host.Api;

public static class DevEndpoints
{
    public static IEndpointRouteBuilder MapDevEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/dev")
            .WithTags("Development & Database Initialization");

        // Initialize all database schemas, tables, sequences, and tenant RLS
        group.MapPost("/init-db", async (IServiceProvider sp, IConfiguration configuration) =>
        {
            var createdSchemas = await DatabaseInitializer.InitializeAsync(sp, configuration);
            return Results.Ok(new
            {
                status = "Initialized",
                createdSchemas,
                message = "All schemas, tables, sequences, and tenant RLS policies verified in PostgreSQL."
            });
        }).WithName("DevInitDatabase");

        // Seed comprehensive demo tenant and role accounts for local manual testing
        group.MapPost("/seed-demo", async (IServiceProvider sp) =>
        {
            var summary = await DemoDataSeeder.SeedAsync(sp);
            return Results.Ok(summary);
        }).WithName("DevSeedDemo");

        // Development helper to simulate a signed UPI gateway webhook callback
        group.MapPost("/fees/confirm-upi", async (
            DevConfirmUpiRequest req,
            IConfiguration configuration,
            TenantContext tenantContext,
            ICommandDispatcher dispatcher,
            CancellationToken ct) =>
        {
            if (req.TenantId != Guid.Empty && !tenantContext.HasTenant)
            {
                tenantContext.SetTenantId(req.TenantId);
            }

            var secret = configuration["Fees:WebhookSecret"]
                ?? throw new InvalidOperationException("Fees:WebhookSecret is not configured.");
            var utr = $"UTR{DateTime.UtcNow:yyyyMMddHHmmss}";
            var sig = FeeWebhookCrypto.ComputeSignature(secret, req.MerchantTransactionRef, "Succeeded", utr, req.Amount);
            var result = await dispatcher.SendAsync(
                new ProcessFeeWebhookCommand(req.MerchantTransactionRef, utr, "Succeeded", req.Amount, sig),
                ct);
            return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
        }).WithName("DevConfirmUpiPayment");

        group.MapPost("/test-notification", async (
            DevTestNotificationRequest? req,
            ICurrentUser currentUser,
            ITenantContext tenantContext,
            IMessagingService messagingService,
            CancellationToken ct) =>
        {
            if (currentUser.UserId is null || tenantContext.TenantId is null)
            {
                return Results.Unauthorized();
            }

            var recipientId = req?.RecipientUserId ?? currentUser.UserId.Value;
            var title = string.IsNullOrWhiteSpace(req?.Title)
                ? "Vidyalaya Test Notification"
                : req.Title.Trim();
            var body = string.IsNullOrWhiteSpace(req?.Body)
                ? "Real-time SignalR and Inbox delivery verified."
                : req.Body.Trim();

            var created = await messagingService.SendTargetedNotificationAsync(
                tenantContext.TenantId.Value,
                title,
                body,
                req?.Type ?? "Announcement",
                req?.Priority ?? "Default",
                "Individual",
                specificRecipientIds: [recipientId],
                targetRoute: req?.TargetRoute ?? "/inbox",
                metadata: req?.Metadata,
                cancellationToken: ct);

            return created is not null
                ? Results.Ok(created)
                : Results.BadRequest(new { error = "SEND_FAILED", message = "Could not dispatch test notification." });
        })
        .RequireAuthorization()
        .WithName("DevSendTestNotification");

        return endpoints;
    }
}

public record DevConfirmUpiRequest(Guid TenantId, string MerchantTransactionRef, decimal Amount);
public record DevTestNotificationRequest(
    Guid? RecipientUserId = null,
    string? Title = null,
    string? Body = null,
    string? Type = null,
    string? Priority = null,
    string? TargetRoute = null,
    Dictionary<string, string>? Metadata = null);
