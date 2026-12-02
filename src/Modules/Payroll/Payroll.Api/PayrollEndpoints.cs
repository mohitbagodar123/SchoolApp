using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Payroll.Application.Commands;
using School.Payroll.Application.Queries;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Payroll.Api;

public static class PayrollEndpoints
{
    public static IEndpointRouteBuilder MapPayrollEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var payroll = endpoints.MapGroup("/api/v1/payroll")
            .WithTags("Payroll")
            .RequireAuthorization();

        payroll.MapGet("/salary-structures", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSalaryStructuresQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.view").WithName("GetSalaryStructures");

        payroll.MapPut("/salary-structures", async (UpsertStaffSalaryStructureCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.manage").WithName("UpsertStaffSalaryStructure");

        payroll.MapGet("/runs", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetPayrollRunsQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.view").WithName("GetPayrollRuns");

        payroll.MapPost("/runs/generate", async (GeneratePayrollRunCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.manage").WithName("GeneratePayrollRun");

        payroll.MapGet("/runs/{id:guid}", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetPayrollRunDetailQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.view").WithName("GetPayrollRunDetail");

        payroll.MapPost("/runs/{runId:guid}/items/{itemId:guid}/adjust", async (Guid runId, Guid itemId, AdjustLineItemRequest body, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new AdjustPayrollLineItemCommand(runId, itemId, body.Adjustment, body.Reason), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.manage").WithName("AdjustPayrollLineItem");

        payroll.MapPost("/runs/{id:guid}/finalize", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new FinalizePayrollRunCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.finalize").WithName("FinalizePayrollRun");

        payroll.MapGet("/runs/{id:guid}/export/csv", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new ExportPayrollCsvQuery(id), ct);
            return result.IsSuccess
                ? Results.File(result.Value, "text/csv", $"payroll-{id}.csv")
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.view").WithName("ExportPayrollCsv");

        payroll.MapGet("/runs/{id:guid}/payslip/{staffId:guid}", async (Guid id, Guid staffId, string? lang, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GeneratePayslipPdfQuery(id, staffId, lang ?? "en"), ct);
            return result.IsSuccess
                ? Results.File(result.Value, "application/pdf", $"payslip-{staffId}.pdf")
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:payroll.view").WithName("GetStaffPayslipPdf");

        return endpoints;
    }

    private static int GetStatusCode(Error error) => error.Type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError
    };
}

public record AdjustLineItemRequest(decimal Adjustment, string Reason);
