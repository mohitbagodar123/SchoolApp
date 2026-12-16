using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Attendance.Contracts.DTOs;
using School.Dashboard.Application.Commands;
using School.Dashboard.Application.Queries;
using School.Dashboard.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.Tenancy.Contracts.DTOs;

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

        adminGroup.MapGet("/attendance-trend", async (
            int? days,
            DateOnly? endDate,
            IQueryHandler<GetAttendanceTrendQuery, List<DailyAttendanceTrendPointDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetAttendanceTrendQuery(days ?? 6, endDate), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetAttendanceTrend");

        adminGroup.MapGet("/financial-growth", async (
            string? period,
            IQueryHandler<GetPrincipalFinancialGrowthQuery, PrincipalFinancialGrowthDto> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetPrincipalFinancialGrowthQuery(period ?? "6m"), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetPrincipalFinancialGrowth");

        adminGroup.MapGet("/expenses", async (
            DateOnly? fromDate,
            DateOnly? toDate,
            string? category,
            bool? includeVoided,
            IQueryHandler<GetSchoolExpensesQuery, List<SchoolExpenseDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(
                new GetSchoolExpensesQuery(fromDate, toDate, category, includeVoided ?? false),
                ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetSchoolExpenses");

        adminGroup.MapPost("/expenses", async (
            RecordSchoolExpenseRequestDto req,
            ICommandDispatcher dispatcher,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RecordSchoolExpenseCommand(
                    req.Title,
                    req.Category,
                    req.Amount,
                    req.ExpenseDate,
                    req.PaymentMode,
                    req.VendorName,
                    req.ReferenceNumber,
                    req.Notes),
                ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("RecordSchoolExpense");

        adminGroup.MapPost("/expenses/{id:guid}/void", async (
            Guid id,
            VoidSchoolExpenseRequestDto? req,
            ICommandDispatcher dispatcher,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new VoidSchoolExpenseCommand(id, req?.Reason), ct);
            return result.IsSuccess
                ? Results.Ok(new { voided = true })
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("VoidSchoolExpense");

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
            var command = new UpdateSchoolLimitsCommand(id, request.MaxStudents);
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

        platformGroup.MapPut("/schools/{id:guid}/billing", async (
            Guid id,
            UpdateSchoolBillingRequestDto request,
            ICommandHandler<UpdateSchoolBillingCommand, bool> handler,
            CancellationToken ct) =>
        {
            var command = new UpdateSchoolBillingCommand(
                id,
                request.PaymentMode,
                request.PaymentStatus,
                request.SubscriptionPlan,
                request.BillingCycle,
                request.SubscriptionAmount,
                request.LastPaymentDate,
                request.NextDueDate,
                request.PaymentReference,
                request.BillingNotes);
            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("UpdateSchoolBilling");

        platformGroup.MapGet("/schools/{id:guid}/payments", async (
            Guid id,
            IQueryHandler<GetSchoolPaymentsQuery, List<SchoolPaymentDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetSchoolPaymentsQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetSchoolPayments");

        platformGroup.MapPost("/schools/{id:guid}/payments", async (
            Guid id,
            RecordSchoolPaymentRequestDto request,
            ICommandHandler<RecordSchoolPaymentCommand, SchoolPaymentDto> handler,
            CancellationToken ct) =>
        {
            var command = new RecordSchoolPaymentCommand(
                id,
                request.Amount,
                request.PaymentMode,
                request.PaymentStatus,
                request.PaidOn,
                request.PeriodLabel,
                request.ReferenceNumber,
                request.Notes,
                request.NextDueDate);
            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/platform/schools/{id}/payments/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("RecordSchoolPayment");

        platformGroup.MapGet("/logins", async (
            Guid? schoolId,
            string? role,
            string? action,
            int? page,
            int? pageSize,
            IQueryHandler<GetPlatformLoginsQuery, List<PlatformLoginEventDto>> handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(
                new GetPlatformLoginsQuery(schoolId, role, action, page ?? 1, pageSize ?? 50),
                ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetPlatformLogins");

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
