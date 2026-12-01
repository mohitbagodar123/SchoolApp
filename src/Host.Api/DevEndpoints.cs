using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using School.Fees.Application.Commands;
using School.Fees.Domain.Entities;
using School.Host.Api.Seeding;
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

        return endpoints;
    }
}

public record DevConfirmUpiRequest(Guid TenantId, string MerchantTransactionRef, decimal Amount);
