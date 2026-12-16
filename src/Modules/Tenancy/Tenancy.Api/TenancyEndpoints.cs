using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Commands.Academic;
using School.Tenancy.Application.Commands.Imports;
using School.Tenancy.Application.Commands.Platform;
using School.Tenancy.Application.Commands.Settings;
using School.Tenancy.Application.Queries.Academic;
using School.Tenancy.Application.Queries.Imports;
using School.Tenancy.Application.Queries.Platform;
using School.Tenancy.Application.Queries.Settings;
using School.Tenancy.Contracts;

namespace School.Tenancy.Api;

public static class TenancyEndpoints
{
    public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        // Platform Schools
        var platform = endpoints.MapGroup("/api/v1/platform/schools")
            .WithTags("Platform - Schools")
            .RequireAuthorization("perm:platform.schools.manage");

        platform.MapPost("/", async (CreateSchoolCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/platform/schools/{result.Value.School.Id}", result.Value)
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

        platform.MapPost("/{schoolId:guid}/imports/upload", (Guid schoolId, IFormFile file, string type, bool? isDryRun, ICommandDispatcher dispatcher, CancellationToken ct) =>
            HandleImportUploadAsync(file, type, isDryRun, schoolId, dispatcher, ct))
            .DisableAntiforgery()
            .WithName("PlatformUploadImport");

        platform.MapPost("/{schoolId:guid}/imports/{id:guid}/commit", (Guid schoolId, Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
            HandleImportCommitAsync(id, schoolId, dispatcher, ct))
            .WithName("PlatformCommitImport");

        platform.MapGet("/{schoolId:guid}/imports/{id:guid}", (Guid schoolId, Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
            HandleImportStatusAsync(id, schoolId, dispatcher, ct))
            .WithName("PlatformGetImportStatus");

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
        }).RequireAuthorization("perm:school.manage").WithName("UpdateSchoolSettings");

        school.MapGet("/settings/staff-attendance", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStaffAttendanceSettingsQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetStaffAttendanceSettings");

        school.MapPut("/settings/staff-attendance", async (UpdateStaffAttendanceSettingsCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:school.manage").WithName("UpdateStaffAttendanceSettings");

        // Official School Signatures & Seal
        school.MapGet("/signatures", async (ITenantContext tenantContext, ISchoolSignatureService signatureService, CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            var dto = await signatureService.GetSignaturesAsync(tenantContext.TenantId.Value, ct);
            return Results.Ok(dto);
        }).WithName("GetSchoolSignatures");

        school.MapPost("/signatures/{role}", async (
            string role,
            HttpRequest request,
            ITenantContext tenantContext,
            ISchoolSignatureService signatureService,
            CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            if (!request.HasFormContentType)
            {
                return Results.Problem("Multipart form data is required.", statusCode: StatusCodes.Status400BadRequest);
            }

            var form = await request.ReadFormAsync(ct);
            var file = form.Files.GetFile("file") ?? (form.Files.Count > 0 ? form.Files[0] : null);
            if (file is null || file.Length == 0)
            {
                return Results.Problem("A PNG or JPG signature image file is required.", statusCode: StatusCodes.Status400BadRequest);
            }

            var signatoryName = form["signatoryName"].FirstOrDefault();
            try
            {
                await using var stream = file.OpenReadStream();
                var dto = await signatureService.SaveSignatureAsync(
                    tenantContext.TenantId.Value,
                    role,
                    stream,
                    file.FileName,
                    signatoryName,
                    ct);
                return Results.Ok(dto);
            }
            catch (ArgumentException ex)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        })
        .DisableAntiforgery()
        .RequireAuthorization("perm:school.manage")
        .WithName("UploadSchoolSignature");

        school.MapGet("/signatures/{role}/image", async (
            string role,
            ITenantContext tenantContext,
            ISchoolSignatureService signatureService,
            CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            try
            {
                var bytes = await signatureService.GetRoleImageBytesAsync(tenantContext.TenantId.Value, role, ct);
                if (bytes is null) return Results.NotFound();
                var contentType = bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50 ? "image/png" : "image/jpeg";
                return Results.File(bytes, contentType);
            }
            catch (ArgumentException ex)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        }).WithName("GetSchoolSignatureImage");

        school.MapDelete("/signatures/{role}", async (
            string role,
            ITenantContext tenantContext,
            ISchoolSignatureService signatureService,
            CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            try
            {
                var dto = await signatureService.DeleteSignatureAsync(tenantContext.TenantId.Value, role, ct);
                return Results.Ok(dto);
            }
            catch (ArgumentException ex)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        }).RequireAuthorization("perm:school.manage").WithName("DeleteSchoolSignature");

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
        }).RequireAuthorization("perm:school.manage").WithName("CreateAcademicYear");

        academic.MapPut("/years/{id:guid}/current", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SetCurrentAcademicYearCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:school.manage").WithName("SetCurrentAcademicYear");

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
        }).RequireAuthorization("perm:school.manage").WithName("CreateClass");

        academic.MapPost("/sections", async (CreateSectionCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/schools/current/academic/sections/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:school.manage").WithName("CreateSection");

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
        }).RequireAuthorization("perm:school.manage").WithName("CreateSubject");

        academic.MapGet("/classes/{classId:guid}/subjects", async (Guid classId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetClassSubjectsQuery(classId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetClassSubjects");

        academic.MapPut("/classes/{classId:guid}/subjects", async (Guid classId, SetClassSubjectsRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SetClassSubjectsCommand(classId, req.Items), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:school.manage").WithName("SetClassSubjects");

        // Imports
        var imports = endpoints.MapGroup("/api/v1/schools/current/imports")
            .WithTags("School - CSV Imports")
            .RequireAuthorization("perm:import.run");

        imports.MapPost("/upload", (IFormFile file, string type, bool? isDryRun, ICommandDispatcher dispatcher, CancellationToken ct) =>
            HandleImportUploadAsync(file, type, isDryRun, null, dispatcher, ct))
            .DisableAntiforgery()
            .WithName("UploadImport");

        imports.MapPost("/{id:guid}/commit", (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
            HandleImportCommitAsync(id, null, dispatcher, ct))
            .WithName("CommitImport");

        imports.MapGet("/{id:guid}", (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
            HandleImportStatusAsync(id, null, dispatcher, ct))
            .WithName("GetImportStatus");

        // INT-010: Download CSV import templates (allowed for both SchoolAdmin and SuperAdmin)
        endpoints.MapGet("/api/v1/schools/current/imports/templates/{type}", (string type, IPermissionChecker permissionChecker) =>
        {
            if (!permissionChecker.HasPermission(Permissions.ImportRun) &&
                !permissionChecker.HasPermission(Permissions.PlatformSchoolsManage))
            {
                return Results.Forbid();
            }

            var (fileName, content) = type.ToLowerInvariant() switch
            {
                "students" => ("students_import_template.csv", "AdmissionNumber,FirstName,LastName,RollNumber,Class,Section,DateOfBirth,Gender,GuardianName,GuardianRelationship,GuardianMobile,Address\nADM-2026-001,Aarav,Sharma,1,Class 10,A,2010-08-15,Male,Vikram Sharma,Father,+919876543210,Sector 4 Bokaro\n"),
                "staff" => ("staff_import_template.csv", "EmployeeCode,FirstName,LastName,Email,Mobile,Role,Designation\nEMP-001,Sunita,Sharma,sunita.sharma@school.edu.in,+919876540002,Teacher,Senior Class Teacher\n"),
                "guardians" => ("guardians_import_template.csv", "Mobile,FirstName,LastName,Email,Address\n+919876543210,Vikram,Sharma,vikram.sharma@example.com,Sector 4 Bokaro\n"),
                _ => (string.Empty, string.Empty)
            };

            if (string.IsNullOrEmpty(fileName))
            {
                return Results.NotFound(new { code = "TEMPLATE_NOT_FOUND", message = "Template type must be 'students', 'staff', or 'guardians'." });
            }

            return Results.File(System.Text.Encoding.UTF8.GetBytes(content), "text/csv", fileName);
        })
        .WithTags("School - CSV Imports")
        .RequireAuthorization()
        .WithName("DownloadImportTemplate");

        return endpoints;
    }

    private static async Task<IResult> HandleImportUploadAsync(
        IFormFile file,
        string type,
        bool? isDryRun,
        Guid? targetSchoolId,
        ICommandDispatcher dispatcher,
        CancellationToken ct)
    {
        const long maxCsvBytes = 5 * 1024 * 1024; // 5 MB limit
        if (file is null || file.Length == 0 || file.Length > maxCsvBytes)
        {
            return Results.BadRequest(new { error = "A valid CSV file (<= 5 MB) must be provided." });
        }

        var safeFileName = Path.GetFileName(file.FileName);
        await using var stream = file.OpenReadStream();
        var command = new UploadImportFileCommand(type, safeFileName, stream, isDryRun ?? true, targetSchoolId);
        var result = await dispatcher.SendAsync(command, ct);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
    }

    private static async Task<IResult> HandleImportCommitAsync(
        Guid id,
        Guid? targetSchoolId,
        ICommandDispatcher dispatcher,
        CancellationToken ct)
    {
        var result = await dispatcher.SendAsync(new CommitImportCommand(id, targetSchoolId), ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
    }

    private static async Task<IResult> HandleImportStatusAsync(
        Guid id,
        Guid? targetSchoolId,
        IQueryDispatcher dispatcher,
        CancellationToken ct)
    {
        var result = await dispatcher.QueryAsync(new GetImportJobStatusQuery(id, targetSchoolId), ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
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
public record SetClassSubjectsRequest(List<ClassSubjectAssignmentItem> Items);
