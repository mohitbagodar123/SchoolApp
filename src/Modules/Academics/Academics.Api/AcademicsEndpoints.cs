using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Academics.Application.Commands;
using School.Academics.Application.Queries;
using School.Academics.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Academics.Api;

public static class AcademicsEndpoints
{
    public static IEndpointRouteBuilder MapAcademicsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var academics = endpoints.MapGroup("/api/v1")
            .WithTags("Academics")
            .RequireAuthorization();

        // Exams
        academics.MapGet("/exams", async (Guid? academicYearId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetExamsQuery(academicYearId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetExams");

        academics.MapPost("/exams", async (CreateExamCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/exams/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("CreateExam");

        academics.MapPost("/exams/{id:guid}/subjects", async (Guid id, AddSubjectRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new AddExamSubjectCommand(id, req.SubjectId, req.ClassRoomId, req.MaxMarks, req.PassingMarks, req.Weightage, req.DisplayOrder);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/exams/{id}/subjects/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("AddExamSubject");

        // Grade Scales
        academics.MapPost("/grade-scales", async (CreateOrUpdateGradeScaleCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("CreateOrUpdateGradeScale");

        // Mark Sheets
        academics.MapGet("/mark-sheets", async (Guid examSubjectId, Guid sectionId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetOrCreateMarkSheetQuery(examSubjectId, sectionId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetMarkSheet");

        // ACA-003: Bulk marks entry with optimistic concurrency
        academics.MapPut("/mark-sheets/{id:guid}/entries", async (Guid id, UpdateEntriesRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new UpdateMarkSheetEntriesCommand(id, req.Entries), ct);
            if (result.IsFailure)
            {
                return Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
            }

            if (result.Value.HasConflicts)
            {
                return Results.Conflict(new
                {
                    code = "MARKS_CONFLICT",
                    message = "Optimistic concurrency conflict. Another user updated one or more entries.",
                    conflicts = result.Value.Conflicts
                });
            }

            return Results.Ok(result.Value);
        }).WithName("UpdateMarkSheetEntries");

        // ACA-004: Workflow transitions
        academics.MapPost("/mark-sheets/{id:guid}/submit", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SubmitMarkSheetCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("SubmitMarkSheet");

        academics.MapPost("/mark-sheets/{id:guid}/approve", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ApproveMarkSheetCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("ApproveMarkSheet");

        academics.MapPost("/mark-sheets/{id:guid}/publish", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new PublishMarkSheetCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("PublishMarkSheet");

        // ACA-005: Admin reopen
        academics.MapPost("/mark-sheets/{id:guid}/reopen", async (Guid id, ReopenMarkSheetRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ReopenMarkSheetCommand(id, req.Reason), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("ReopenMarkSheet");

        // Student results & trends (ACA-011)
        academics.MapGet("/students/{id:guid}/results", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentResultsQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetStudentResults");

        // Report Cards (ACA-007, ACA-008, ACA-010)
        academics.MapGet("/report-cards", async (Guid studentId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetReportCardsQuery(studentId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetReportCards");

        academics.MapPost("/report-cards/generate", async (GenerateReportCardsRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new GenerateReportCardsCommand(req.ExamId, req.SectionId, req.Language ?? "en"), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GenerateReportCards");

        academics.MapGet("/report-cards/{id:guid}/download", async (Guid id, string? lang, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetReportCardDownloadQuery(id, lang ?? "en"), ct);
            return result.IsSuccess
                ? Results.File(result.Value.FileBytes, "application/pdf", result.Value.FileName)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("DownloadReportCard");

        academics.MapPost("/report-cards/{id:guid}/read", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new MarkReportCardReadCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(new { read = true })
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("MarkReportCardRead");

        return endpoints;
    }

    private static int GetStatusCode(Error error) => error.Code switch
    {
        "MARKS_OUT_OF_RANGE" => StatusCodes.Status422UnprocessableEntity,
        "INVALID_TRANSITION" => StatusCodes.Status422UnprocessableEntity,
        "REASON_REQUIRED" => StatusCodes.Status422UnprocessableEntity,
        "MARKS_SHEET_NOT_DRAFT" => StatusCodes.Status400BadRequest,
        _ => error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        }
    };
}

public record AddSubjectRequest(
    Guid SubjectId,
    Guid ClassRoomId,
    decimal MaxMarks,
    decimal PassingMarks,
    decimal Weightage,
    int DisplayOrder = 0);

public record UpdateEntriesRequest(
    List<MarksBulkUpdateItemDto> Entries);

public record ReopenMarkSheetRequest(
    string Reason);

public record GenerateReportCardsRequest(
    Guid ExamId,
    Guid SectionId,
    string? Language);
