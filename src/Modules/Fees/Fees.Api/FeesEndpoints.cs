using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using School.Fees.Application.Commands;
using School.Fees.Application.Queries;
using School.Fees.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Fees.Api;

public static class FeesEndpoints
{
    public static IEndpointRouteBuilder MapFeesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var fees = endpoints.MapGroup("/api/v1/fees")
            .WithTags("Fees & UPI Payments")
            .RequireAuthorization();

        // FEE-001: Fee Structures
        fees.MapGet("/structures", async (Guid? classRoomId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetFeeStructuresQuery(classRoomId), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.read").WithName("GetFeeStructures");

        fees.MapPost("/structures", async (CreateFeeStructureCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/fees/structures/{result.Value.Id}", result.Value)
                : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("CreateFeeStructure");

        fees.MapPut("/structures/{id:guid}", async (Guid id, UpdateFeeStructureRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateFeeStructureCommand(
                    id,
                    req.TermName,
                    req.DueDate,
                    req.UpiVpa,
                    req.IsActive,
                    req.Items,
                    req.LateFeeGraceDays,
                    req.LateFeeFlatAmount,
                    req.LateFeePerDayAmount,
                    req.LateFeeMaxAmount),
                ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("UpdateFeeStructure");

        fees.MapDelete("/structures/{id:guid}", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DeleteFeeStructureCommand(id), ct);
            return result.IsSuccess ? Results.NoContent() : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("DeleteFeeStructure");

        fees.MapPost("/structures/{id:guid}/publish-section/{sectionId:guid}", async (Guid id, Guid sectionId, decimal? concession, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new GenerateInvoicesForSectionCommand(id, sectionId, concession ?? 0m), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("GenerateSectionFeeInvoices");

        fees.MapPost("/structures/{id:guid}/publish-class", async (Guid id, decimal? concession, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new GenerateInvoicesForClassCommand(id, concession ?? 0m), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("GenerateClassFeeInvoices");

        // FEE-001 & FEE-002: Invoices & Summary
        fees.MapGet("/invoices", async (Guid? studentId, string? status, string? className, string? termName, string? searchTerm, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetFeeInvoicesQuery(studentId, status, className, termName, searchTerm), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.read").WithName("GetFeeInvoices");

        fees.MapPost("/invoices", async (CreateStudentInvoiceCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/fees/invoices/{result.Value.Id}", result.Value)
                : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("CreateStudentFeeInvoice");

        fees.MapGet("/summary", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetFeeSummaryQuery(), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.read").WithName("GetFeeSummary");

        fees.MapGet("/analytics/classes", async (string? termName, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetClassFeeSummariesQuery(termName), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("GetClassFeeSummaries");

        // FEE-002: Initiate UPI Intent or Record Counter Payment
        fees.MapPost("/invoices/{id:guid}/pay-intent", async (Guid id, InitiateUpiRequest? req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new InitiateUpiPaymentCommand(id, req?.Amount), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.pay").WithName("InitiateUpiPayment");

        fees.MapPost("/invoices/{id:guid}/record-offline", async (Guid id, RecordOfflinePaymentRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new RecordOfflineFeePaymentCommand(id, req.Amount, req.Method, req.ReferenceNo, req.Notes), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("RecordOfflineFeePayment");

        fees.MapPost("/payments/{id:guid}/submit-utr", async (Guid id, SubmitUpiUtrRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SubmitUpiUtrCommand(id, req.UtrNumber, req.Notes), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.pay").WithName("SubmitUpiUtr");

        fees.MapGet("/payments/pending-verification", async (string? status, string? searchTerm, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetPendingUpiVerificationsQuery(status, searchTerm), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("GetPendingUpiVerifications");

        fees.MapPost("/payments/{id:guid}/verify", async (Guid id, VerifyUpiPaymentRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new VerifyUpiPaymentCommand(id, req.Approved, req.RejectionReason), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("VerifyUpiPayment");

        // FEE-003: Receipt QuestPDF download
        fees.MapGet("/payments/{id:guid}/receipt", async (Guid id, string? lang, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetFeeReceiptDownloadQuery(id, lang ?? "en"), ct);
            return result.IsSuccess
                ? Results.File(result.Value.FileBytes, "application/pdf", result.Value.FileName)
                : MapError(result.Error);
        }).RequireAuthorization("perm:fees.read").WithName("DownloadFeeReceipt");

        // FEE-004: Dispatch Due Reminders
        fees.MapPost("/reminders/dispatch", async (int? daysAhead, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DispatchFeeRemindersCommand(daysAhead ?? 3), ct);
            return result.IsSuccess ? Results.Ok(new { remindersQueued = result.Value }) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("DispatchFeeReminders");

        // FEE-005: Late Fee Automation
        fees.MapPost("/invoices/apply-late-fees", async (DateOnly? asOfDate, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ApplyOverdueLateFeesCommand(asOfDate), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("ApplyOverdueLateFees");

        // FEE-006: Advance Fee Credits
        fees.MapGet("/credits/{studentId:guid}", async (Guid studentId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentFeeCreditQuery(studentId), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.read").WithName("GetStudentFeeCredit");

        fees.MapPost("/credits", async (RecordAdvanceFeeCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("RecordAdvanceFee");

        fees.MapPost("/invoices/{id:guid}/apply-credit", async (Guid id, ApplyCreditRequest? req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ApplyStudentCreditToInvoiceCommand(id, req?.Amount, req?.Notes), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("ApplyStudentCreditToInvoice");

        // FEE-007: Cash Counter Shift Sessions
        fees.MapGet("/counter-sessions/active", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetActiveCashCounterSessionQuery(), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("GetActiveCashCounterSession");

        fees.MapGet("/counter-sessions", async (int? limit, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetCashCounterSessionsQuery(limit ?? 30), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("GetCashCounterSessions");

        fees.MapPost("/counter-sessions/open", async (OpenCashCounterSessionCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("OpenCashCounterSession");

        fees.MapPost("/counter-sessions/{id:guid}/close", async (Guid id, CloseCounterSessionRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new CloseCashCounterSessionCommand(id, req.DeclaredCashAmount, req.Notes), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        }).RequireAuthorization("perm:fees.manage").WithName("CloseCashCounterSession");

        // FEE-003: Payment Gateway Webhook (anonymous, HMAC-SHA256 verified before touching TenantContext or DB)
        endpoints.MapPost("/api/v1/fees/webhooks/payment", async (
            FeeWebhookRequest req,
            HttpRequest httpReq,
            IConfiguration configuration,
            TenantContext tenantContext,
            ICommandDispatcher dispatcher,
            CancellationToken ct) =>
        {
            var secret = configuration["Fees:WebhookSecret"];
            if (string.IsNullOrWhiteSpace(secret))
            {
                return Results.Problem("Webhook verification secret is not configured.", statusCode: StatusCodes.Status500InternalServerError);
            }

            var signature = httpReq.Headers["X-Fee-Signature"].FirstOrDefault() ?? req.Signature ?? string.Empty;
            if (!FeeWebhookCrypto.VerifySignature(secret, req.MerchantTransactionRef, req.Status, req.ProviderTransactionId, req.Amount, signature))
            {
                return Results.Problem("Payment webhook signature verification failed.", statusCode: StatusCodes.Status401Unauthorized);
            }

            if (req.TenantId != Guid.Empty && !tenantContext.HasTenant)
            {
                tenantContext.SetTenantId(req.TenantId);
            }

            var result = await dispatcher.SendAsync(
                new ProcessFeeWebhookCommand(req.MerchantTransactionRef, req.ProviderTransactionId, req.Status, req.Amount, signature),
                ct);
            return result.IsSuccess ? Results.Ok(result.Value) : MapError(result.Error);
        })
        .AllowAnonymous()
        .WithTags("Fees & UPI Payments")
        .WithName("FeePaymentWebhook");

        return endpoints;
    }

    private static IResult MapError(Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };
        return Results.Problem(error.Description, statusCode: statusCode, title: error.Code);
    }
}

public record UpdateFeeStructureRequest(
    string TermName,
    DateOnly DueDate,
    string UpiVpa,
    bool IsActive,
    List<FeeHeadItemDto> Items,
    int LateFeeGraceDays = 0,
    decimal LateFeeFlatAmount = 0m,
    decimal LateFeePerDayAmount = 0m,
    decimal? LateFeeMaxAmount = null);

public record ApplyCreditRequest(decimal? Amount, string? Notes);

public record CloseCounterSessionRequest(decimal DeclaredCashAmount, string? Notes);

public record InitiateUpiRequest(decimal? Amount);

public record SubmitUpiUtrRequest(string UtrNumber, string? Notes);

public record VerifyUpiPaymentRequest(bool Approved, string? RejectionReason);

public record RecordOfflinePaymentRequest(
    decimal Amount,
    string Method,
    string? ReferenceNo,
    string? Notes);

public record FeeWebhookRequest(
    Guid TenantId,
    string MerchantTransactionRef,
    string ProviderTransactionId,
    string Status,
    decimal Amount,
    string? Signature);
