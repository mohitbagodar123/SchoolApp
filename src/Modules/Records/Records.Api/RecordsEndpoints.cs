using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Records.Application.Commands.Guardians;
using School.Records.Application.Commands.Students;
using School.Records.Application.Queries.Students;
using School.SharedKernel.CQRS;

namespace School.Records.Api;

public static class RecordsEndpoints
{
    public static IEndpointRouteBuilder MapRecordsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var students = endpoints.MapGroup("/api/v1/students")
            .WithTags("Records - Students")
            .RequireAuthorization();

        // STU-006: Search & filter students
        students.MapGet("/search", async (string? q, Guid? classId, Guid? sectionId, int? page, int? pageSize, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new SearchStudentsQuery(q, classId, sectionId, page ?? 1, pageSize ?? 50), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("SearchStudents");

        // STU-001: Get student profile
        students.MapGet("/{id:guid}", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentByIdQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetStudentById");

        // STU-001: Create student
        students.MapPost("/", async (CreateStudentCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/students/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("CreateStudent");

        // STU-007: Soft delete
        students.MapDelete("/{id:guid}", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SoftDeleteStudentCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("SoftDeleteStudent");

        // STU-002: Link guardian
        students.MapPost("/{id:guid}/guardians", async (Guid id, LinkGuardianRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new LinkGuardianCommand(id, req.Mobile, req.FirstName, req.LastName, req.Relationship, req.Email, req.Address, req.IsPrimaryContact, req.CanPickUp);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("LinkGuardian");

        // STU-004, STU-005: Sensitive info read & update
        students.MapGet("/{id:guid}/sensitive", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentSensitiveInfoQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetStudentSensitiveInfo");

        students.MapPut("/{id:guid}/sensitive", async (Guid id, UpdateSensitiveInfoRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new UpdateStudentSensitiveInfoCommand(id, req.MedicalNotes, req.DisabilityDetails, req.GovtIdNumber);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("UpdateStudentSensitiveInfo");

        // STU-002, STU-003: Guardian's linked children
        var guardians = endpoints.MapGroup("/api/v1/guardians")
            .WithTags("Records - Guardians")
            .RequireAuthorization();

        guardians.MapGet("/children", async (string mobile, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetLinkedChildrenForParentQuery(mobile), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetLinkedChildren");

        // STU-009, STU-010, DPDP-001: Consents
        var consents = endpoints.MapGroup("/api/v1/consents")
            .WithTags("Records - Consents")
            .RequireAuthorization();

        consents.MapPost("/", async (RecordConsentCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("RecordConsent");

        consents.MapPost("/{id:guid}/withdraw", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new WithdrawConsentCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("WithdrawConsent");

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

public record LinkGuardianRequest(
    string Mobile,
    string FirstName,
    string LastName,
    string Relationship,
    string? Email,
    string? Address,
    bool IsPrimaryContact = true,
    bool CanPickUp = true);

public record UpdateSensitiveInfoRequest(
    string? MedicalNotes,
    string? DisabilityDetails,
    string? GovtIdNumber);
