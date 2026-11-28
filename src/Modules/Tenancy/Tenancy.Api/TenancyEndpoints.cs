using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.SharedKernel.CQRS;
using School.Tenancy.Application.Commands.Academic;
using School.Tenancy.Application.Commands.Imports;
using School.Tenancy.Application.Commands.Platform;
using School.Tenancy.Application.Commands.Settings;
using School.Tenancy.Application.Queries.Academic;
using School.Tenancy.Application.Queries.Imports;
using School.Tenancy.Application.Queries.Platform;
using School.Tenancy.Application.Queries.Settings;

namespace School.Tenancy.Api;

public static class TenancyEndpoints
{
    public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        // Platform Schools
        var platform = endpoints.MapGroup("/api/v1/platform/schools")
            .WithTags("Platform - Schools")
            .RequireAuthorization();

        platform.MapPost("/", async (CreateSchoolCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/platform/schools/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("CreateSchool");

        platform.MapGet("/", async (int? page, int? pageSize, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSchoolsListQuery(page ?? 1, pageSize ?? 50), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetSchools");

        platform.MapGet("/{id:guid}", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSchoolByIdQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetSchoolById");

        platform.MapPut("/{id:guid}/suspend", async (Guid id, SuspendSchoolRequest request, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SuspendSchoolCommand(id, request.Reason), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("SuspendSchool");

        platform.MapPut("/{id:guid}/reactivate", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ReactivateSchoolCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("ReactivateSchool");

        // Current School & Settings
        var school = endpoints.MapGroup("/api/v1/schools/current")
            .WithTags("School - Current")
            .RequireAuthorization();

        school.MapGet("/settings", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSchoolSettingsQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetSchoolSettings");

        school.MapPut("/settings", async (UpdateSchoolSettingsCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("UpdateSchoolSettings");

        // Academic Structure
        var academic = endpoints.MapGroup("/api/v1/schools/current/academic")
            .WithTags("School - Academic Structure")
            .RequireAuthorization();

        academic.MapGet("/years", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetAcademicYearsQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetAcademicYears");

        academic.MapPost("/years", async (CreateAcademicYearCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/schools/current/academic/years/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("CreateAcademicYear");

        academic.MapPut("/years/{id:guid}/current", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SetCurrentAcademicYearCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("SetCurrentAcademicYear");

        academic.MapGet("/classes", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetClassesWithSectionsQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetClassesWithSections");

        academic.MapPost("/classes", async (CreateClassRoomCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/schools/current/academic/classes/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("CreateClass");

        academic.MapPost("/sections", async (CreateSectionCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/schools/current/academic/sections/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("CreateSection");

        academic.MapGet("/subjects", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSubjectsQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetSubjects");

        academic.MapPost("/subjects", async (CreateSubjectCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/schools/current/academic/subjects/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("CreateSubject");

        // Imports
        var imports = endpoints.MapGroup("/api/v1/schools/current/imports")
            .WithTags("School - CSV Imports")
            .RequireAuthorization();

        imports.MapPost("/upload", async (IFormFile file, string type, bool? isDryRun, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            if (file is null || file.Length == 0)
            {
                return Results.BadRequest(new { error = "A valid CSV file must be provided." });
            }

            await using var stream = file.OpenReadStream();
            var command = new UploadImportFileCommand(type, file.FileName, stream, isDryRun ?? true);
            var result = await dispatcher.SendAsync(command, ct);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).DisableAntiforgery().WithName("UploadImport");

        imports.MapPost("/{id:guid}/commit", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new CommitImportCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("CommitImport");

        imports.MapGet("/{id:guid}", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetImportJobStatusQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetImportStatus");

        return endpoints;
    }

    private static int GetStatusCode(School.SharedKernel.Primitives.ErrorType type) => type switch
    {
        School.SharedKernel.Primitives.ErrorType.NotFound => StatusCodes.Status404NotFound,
        School.SharedKernel.Primitives.ErrorType.Validation => StatusCodes.Status400BadRequest,
        School.SharedKernel.Primitives.ErrorType.Conflict => StatusCodes.Status409Conflict,
        School.SharedKernel.Primitives.ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        School.SharedKernel.Primitives.ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError
    };
}

public record SuspendSchoolRequest(string Reason);
