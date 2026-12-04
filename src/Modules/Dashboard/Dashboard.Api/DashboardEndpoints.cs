using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Dashboard.Application.Commands;
using School.Dashboard.Application.Queries;
using School.Dashboard.Contracts.DTOs;
using School.SharedKernel.CQRS;

namespace School.Dashboard.Api;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        // 1. School Admin Dashboard
        var adminGroup = endpoints.MapGroup("/api/v1/dashboard")
            .WithTags("Dashboard - School Admin")
            .RequireAuthorization("perm:dashboard.read");

        adminGroup.MapGet("/admin", async (
            DateOnly? date,
            IQueryHandler<GetSchoolAdminDashboardQuery, SchoolAdminDashboardDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetSchoolAdminDashboardQuery(date), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetSchoolAdminDashboard");

        // 2. Teacher Assignments (ADM-002)
        var assignmentGroup = endpoints.MapGroup("/api/v1/dashboard/teacher-assignments")
            .WithTags("Dashboard - Teacher Assignments")
            .RequireAuthorization();

        assignmentGroup.MapGet("/", async (
            Guid? sectionId,
            Guid? teacherUserId,
            IQueryHandler<GetTeacherAssignmentsQuery, List<TeacherAssignmentDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetTeacherAssignmentsQuery(sectionId, teacherUserId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.read").WithName("GetTeacherAssignments");

        assignmentGroup.MapPost("/", async (
            AssignTeacherRequestDto request,
            ICommandHandler<AssignTeacherCommand, TeacherAssignmentDto> handler,
            CancellationToken ct) =>
        {
            var command = new AssignTeacherCommand(
                request.ClassRoomId,
                request.SectionId,
                request.TeacherUserId,
                request.SubjectId,
                request.IsClassTeacher);

            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/dashboard/teacher-assignments/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("CreateTeacherAssignment");

        assignmentGroup.MapDelete("/{id:guid}", async (
            Guid id,
            ICommandHandler<RemoveTeacherAssignmentCommand, bool> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new RemoveTeacherAssignmentCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("RemoveTeacherAssignment");

        // 3. Substitute Grants (ADM-003)
        var substituteGroup = endpoints.MapGroup("/api/v1/dashboard/substitutes")
            .WithTags("Dashboard - Substitute Grants")
            .RequireAuthorization();

        substituteGroup.MapGet("/", async (
            Guid? sectionId,
            DateOnly? onDate,
            IQueryHandler<GetSubstituteGrantsQuery, List<SubstituteGrantDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetSubstituteGrantsQuery(sectionId, onDate), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.read").WithName("GetSubstituteGrants");

        substituteGroup.MapPost("/", async (
            CreateSubstituteGrantRequestDto request,
            ICommandHandler<CreateSubstituteGrantCommand, SubstituteGrantDto> handler,
            CancellationToken ct) =>
        {
            var command = new CreateSubstituteGrantCommand(
                request.SectionId,
                request.SubstituteTeacherUserId,
                request.StartDate,
                request.EndDate,
                request.Reason);

            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/dashboard/substitutes/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("CreateSubstituteGrant");

        substituteGroup.MapDelete("/{id:guid}", async (
            Guid id,
            ICommandHandler<RevokeSubstituteGrantCommand, bool> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new RevokeSubstituteGrantCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("RevokeSubstituteGrant");

        // 4. Platform Console (PLT-001, PLT-002, PLT-003)
        var platformGroup = endpoints.MapGroup("/api/v1/platform")
            .WithTags("Platform - Console Overview")
            .RequireAuthorization("perm:platform.schools.manage");

        platformGroup.MapGet("/overview", async (
            IQueryHandler<GetPlatformOverviewQuery, PlatformOverviewDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetPlatformOverviewQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetPlatformOverview");

        platformGroup.MapGet("/schools/summary", async (
            int? page,
            int? pageSize,
            IQueryHandler<GetPlatformSchoolsQuery, List<PlatformSchoolSummaryDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetPlatformSchoolsQuery(page ?? 1, pageSize ?? 50), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetPlatformSchoolsSummary");

        platformGroup.MapPut("/schools/{id:guid}/limits", async (
            Guid id,
            UpdateSchoolLimitsRequestDto request,
            ICommandHandler<UpdateSchoolLimitsCommand, bool> handler,
            CancellationToken ct) =>
        {
            var command = new UpdateSchoolLimitsCommand(id, request.MaxStudents, request.SmsMonthlyCap);
            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("UpdateSchoolLimits");

        platformGroup.MapPost("/schools/{id:guid}/reset-principal-password", async (
            Guid id,
            ResetPrincipalPasswordRequestDto? request,
            ICommandHandler<ResetPrincipalPasswordCommand, ResetPrincipalPasswordResultDto> handler,
            CancellationToken ct) =>
        {
            var command = new ResetPrincipalPasswordCommand(id, request?.TemporaryPassword);
            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("ResetPrincipalPassword");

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
