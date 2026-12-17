using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Records.Application.Commands.Guardians;
using School.Records.Application.Commands.Staff;
using School.Records.Application.Commands.Students;
using School.Records.Application.Queries.Staff;
using School.Records.Application.Queries.Students;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;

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
        students.MapGet("/search", async (string? q, Guid? classId, Guid? sectionId, int? page, int? pageSize, IQueryDispatcher dispatcher, HttpContext httpContext, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new SearchStudentsQuery(q, classId, sectionId, page ?? 1, pageSize ?? 50), ct);
            if (!result.IsSuccess)
            {
                return Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
            }

            var countResult = await dispatcher.QueryAsync(new CountStudentsQuery(q, classId, sectionId), ct);
            if (countResult.IsSuccess)
            {
                httpContext.Response.Headers["X-Total-Count"] = countResult.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            return Results.Ok(result.Value);
        }).RequireAuthorization("perm:students.read").WithName("SearchStudents");

        // STU-001: Get student profile
        students.MapGet("/{id:guid}", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentByIdQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.read").WithName("GetStudentById");

        // STU-001: Create student
        students.MapPost("/", async (CreateStudentCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/students/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("CreateStudent");

        students.MapPut("/{id:guid}", async (Guid id, UpdateStudentRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new UpdateStudentCommand(
                id,
                req.FirstName,
                req.LastName,
                req.DateOfBirth,
                req.Gender,
                req.ClassRoomId,
                req.SectionId,
                req.RollNumber,
                req.Address,
                req.PreviousSchool,
                req.PhotoUrl,
                req.IsActive,
                req.ElectiveSubjectIds,
                req.AcademicYearId);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("UpdateStudent");

        students.MapGet("/{id:guid}/electives", async (Guid id, Guid? academicYearId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentElectivesQuery(id, academicYearId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.read").WithName("GetStudentElectives");

        students.MapPut("/{id:guid}/electives", async (Guid id, SetStudentElectivesRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SetStudentElectivesCommand(id, req.SubjectIds, req.AcademicYearId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("SetStudentElectives");

        var sectionsGroup = endpoints.MapGroup("/api/v1/sections")
            .WithTags("Records - Electives")
            .RequireAuthorization();

        sectionsGroup.MapGet("/{sectionId:guid}/electives", async (Guid sectionId, Guid? academicYearId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSectionElectivesQuery(sectionId, academicYearId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.read").WithName("GetSectionElectives");

        sectionsGroup.MapPut("/{sectionId:guid}/electives/bulk", async (Guid sectionId, BulkSectionElectivesRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new BulkSetSectionElectivesCommand(sectionId, req.SubjectId, req.SelectedStudentIds, req.AcademicYearId), ct);
            return result.IsSuccess
                ? Results.Ok(new { updatedCount = result.Value })
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("BulkSetSectionElectives");

        // STU-007: Soft delete
        students.MapDelete("/{id:guid}", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SoftDeleteStudentCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("SoftDeleteStudent");

        // STU-002: Link guardian
        students.MapPost("/{id:guid}/guardians", async (Guid id, LinkGuardianRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new LinkGuardianCommand(id, req.Mobile, req.FirstName, req.LastName, req.Relationship, req.Email, req.Address, req.IsPrimaryContact, req.CanPickUp);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("LinkGuardian");

        // STU-004, STU-005: Sensitive info read & update
        students.MapGet("/{id:guid}/sensitive", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentSensitiveInfoQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:records.sensitive.read").WithName("GetStudentSensitiveInfo");

        students.MapPut("/{id:guid}/sensitive", async (Guid id, UpdateSensitiveInfoRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new UpdateStudentSensitiveInfoCommand(id, req.MedicalNotes, req.DisabilityDetails, req.GovtIdNumber);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("UpdateStudentSensitiveInfo");

        // STU-002, STU-003: Guardian's linked children
        var guardians = endpoints.MapGroup("/api/v1/guardians")
            .WithTags("Records - Guardians")
            .RequireAuthorization();

        guardians.MapGet("/children", async (string? mobile, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetLinkedChildrenForParentQuery(mobile ?? string.Empty), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetLinkedChildren");

        guardians.MapPost("/{guardianId:guid}/reset-pin", async (Guid guardianId, ResetGuardianPinRequest? req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ResetGuardianPinCommand(guardianId, req?.TemporaryPin), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("ResetGuardianPin");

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

        // Staff & Teacher Management
        var staff = endpoints.MapGroup("/api/v1/staff")
            .WithTags("Records - Staff")
            .RequireAuthorization();

        staff.MapGet("/", async (string? role, string? q, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStaffListQuery(role, q), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.read").WithName("GetStaffList");

        staff.MapGet("/{id:guid}", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStaffByIdQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.read").WithName("GetStaffById");

        staff.MapPost("/", async (CreateStaffCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/staff/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("CreateStaff");

        staff.MapPut("/{id:guid}", async (Guid id, UpdateStaffRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new UpdateStaffCommand(
                id,
                req.EmployeeCode,
                req.FirstName,
                req.LastName,
                req.Email,
                req.Mobile,
                req.Role,
                req.Designation,
                req.PhotoUrl);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("UpdateStaff");

        staff.MapDelete("/{id:guid}", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SoftDeleteStaffCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("SoftDeleteStaff");

        staff.MapPost("/{id:guid}/credentials", async (Guid id, IssueStaffCredentialsRequest? req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new IssueStaffCredentialsCommand(id, req?.TemporaryPassword), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("IssueStaffCredentials");

        staff.MapGet("/assignments", async (Guid? sectionId, Guid? staffId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetTeachingAssignmentsQuery(sectionId, staffId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.read").WithName("GetTeachingAssignments");

        staff.MapPost("/{id:guid}/assignments", async (Guid id, AssignTeacherRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new AssignTeacherCommand(id, req.SectionId, req.SubjectId, req.IsClassTeacher);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/staff/{id}/assignments/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("AssignTeacher");

        staff.MapDelete("/assignments/{assignmentId:guid}", async (Guid assignmentId, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new RemoveTeachingAssignmentCommand(assignmentId), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("RemoveTeachingAssignment");

        // Staff Digital Signatures (Self-Service & Admin)
        staff.MapGet("/me/signature", async (ITenantContext tenantContext, IStaffSignatureService sigService, CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            var staffId = await sigService.ResolveCurrentStaffIdAsync(tenantContext.TenantId.Value, ct);
            if (!staffId.HasValue) return Results.NotFound(new { message = "No staff profile linked to current user." });
            var bytes = await sigService.GetStaffSignatureBytesAsync(tenantContext.TenantId.Value, staffId.Value, ct);
            return Results.Ok(new
            {
                staffId = staffId.Value,
                isConfigured = bytes is { Length: > 0 },
                imageUrl = bytes is { Length: > 0 } ? $"/api/v1/staff/{staffId.Value}/signature/image" : null
            });
        }).WithName("GetMyStaffSignature");

        staff.MapPost("/me/signature", async (HttpRequest request, ITenantContext tenantContext, IStaffSignatureService sigService, CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            var staffId = await sigService.ResolveCurrentStaffIdAsync(tenantContext.TenantId.Value, ct);
            if (!staffId.HasValue) return Results.NotFound(new { message = "No staff profile linked to current user." });
            if (!request.HasFormContentType) return Results.Problem("Multipart form data is required.", statusCode: StatusCodes.Status400BadRequest);
            var form = await request.ReadFormAsync(ct);
            var file = form.Files.GetFile("file") ?? (form.Files.Count > 0 ? form.Files[0] : null);
            if (file is null || file.Length == 0) return Results.Problem("A PNG or JPG signature image file is required.", statusCode: StatusCodes.Status400BadRequest);
            try
            {
                await using var stream = file.OpenReadStream();
                var url = await sigService.SaveStaffSignatureAsync(tenantContext.TenantId.Value, staffId.Value, stream, file.FileName, ct);
                return Results.Ok(new { staffId = staffId.Value, isConfigured = true, imageUrl = url });
            }
            catch (ArgumentException ex)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        }).DisableAntiforgery().WithName("UploadMyStaffSignature");

        staff.MapDelete("/me/signature", async (ITenantContext tenantContext, IStaffSignatureService sigService, CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            var staffId = await sigService.ResolveCurrentStaffIdAsync(tenantContext.TenantId.Value, ct);
            if (!staffId.HasValue) return Results.NotFound();
            await sigService.DeleteStaffSignatureAsync(tenantContext.TenantId.Value, staffId.Value, ct);
            return Results.NoContent();
        }).WithName("DeleteMyStaffSignature");

        staff.MapPost("/{id:guid}/signature", async (Guid id, HttpRequest request, ITenantContext tenantContext, IStaffSignatureService sigService, CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            if (!request.HasFormContentType) return Results.Problem("Multipart form data is required.", statusCode: StatusCodes.Status400BadRequest);
            var form = await request.ReadFormAsync(ct);
            var file = form.Files.GetFile("file") ?? (form.Files.Count > 0 ? form.Files[0] : null);
            if (file is null || file.Length == 0) return Results.Problem("A PNG or JPG signature image file is required.", statusCode: StatusCodes.Status400BadRequest);
            try
            {
                await using var stream = file.OpenReadStream();
                var url = await sigService.SaveStaffSignatureAsync(tenantContext.TenantId.Value, id, stream, file.FileName, ct);
                return Results.Ok(new { staffId = id, isConfigured = true, imageUrl = url });
            }
            catch (KeyNotFoundException ex)
            {
                return Results.NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        }).DisableAntiforgery().RequireAuthorization("perm:staff.manage").WithName("UploadStaffSignature");

        staff.MapGet("/{id:guid}/signature/image", async (Guid id, ITenantContext tenantContext, IStaffSignatureService sigService, CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            var bytes = await sigService.GetStaffSignatureBytesAsync(tenantContext.TenantId.Value, id, ct);
            if (bytes is null) return Results.NotFound();
            var contentType = bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50 ? "image/png" : "image/jpeg";
            return Results.File(bytes, contentType);
        }).WithName("GetStaffSignatureImage");

        staff.MapDelete("/{id:guid}/signature", async (Guid id, ITenantContext tenantContext, IStaffSignatureService sigService, CancellationToken ct) =>
        {
            if (!tenantContext.TenantId.HasValue) return Results.Unauthorized();
            await sigService.DeleteStaffSignatureAsync(tenantContext.TenantId.Value, id, ct);
            return Results.NoContent();
        }).RequireAuthorization("perm:staff.manage").WithName("DeleteStaffSignature");

        // Session-End Promotions & Transfer Certificate
        var promotions = endpoints.MapGroup("/api/v1/records/promotions")
            .WithTags("Records - Promotions")
            .RequireAuthorization();

        promotions.MapPost("/preview", async (PreviewSectionPromotionCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:records.promotion.draft").WithName("PreviewSectionPromotion");

        promotions.MapPut("/{batchId:guid}/decisions", async (Guid batchId, List<UpdatePromotionDecisionItem> decisions, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new UpdatePromotionBatchDecisionsCommand(batchId, decisions), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:records.promotion.draft").WithName("UpdatePromotionBatchDecisions");

        promotions.MapPost("/{batchId:guid}/execute", async (Guid batchId, bool? blockOnPendingFeeDues, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ExecutePromotionBatchCommand(batchId, blockOnPendingFeeDues ?? false), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:records.promotion.execute").WithName("ExecutePromotionBatch");

        students.MapGet("/{id:guid}/tc", async (Guid id, string? className, string? reason, string? lang, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GenerateTransferCertificateQuery(id, className, reason ?? "Course Completed", lang ?? "en"), ct);
            return result.IsSuccess
                ? Results.File(result.Value, "application/pdf", $"tc-{id}.pdf")
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.read").WithName("DownloadStudentTcPdf");

        students.MapGet("/{id:guid}/bonafide", async (Guid id, string? className, string? academicYear, string? purpose, string? lang, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GenerateBonafideCertificateQuery(
                id,
                className,
                academicYear ?? "2026-27",
                purpose ?? "General Verification",
                lang ?? "en"), ct);
            return result.IsSuccess
                ? Results.File(result.Value, "application/pdf", $"bonafide-{id}.pdf")
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.read").WithName("DownloadStudentBonafidePdf");

        students.MapGet("/udise-export", async (Guid? classRoomId, bool? includeInactive, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new ExportUdiseStudentsQuery(classRoomId, includeInactive ?? false), ct);
            return result.IsSuccess
                ? Results.File(result.Value.CsvBytes, "text/csv; charset=utf-8", result.Value.FileName)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.read").WithName("ExportUdiseStudentsCsv");

        var certificates = endpoints.MapGroup("/api/v1/records/certificates")
            .WithTags("Records - Certificates")
            .RequireAuthorization("perm:records.certificates.issue");

        certificates.MapGet("/", async (Guid? studentId, string? type, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetCertificateIssuancesQuery(studentId, type), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("GetCertificateIssuances");

        certificates.MapPost("/students/{studentId:guid}/issue", async (
            Guid studentId,
            IssueCertificateRequest request,
            ICommandDispatcher dispatcher,
            CancellationToken ct) =>
        {
            var command = new IssueCertificateCommand(
                studentId,
                request.Type,
                request.ClassName,
                request.Details,
                request.AcademicYear,
                request.Language,
                request.OpId);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/records/certificates/{result.Value.Id}/pdf", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("IssueStudentCertificate");

        certificates.MapGet("/{issuanceId:guid}/pdf", async (
            Guid issuanceId,
            IQueryDispatcher dispatcher,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetIssuedCertificateDocumentQuery(issuanceId), ct);
            return result.IsSuccess
                ? Results.File(result.Value.PdfBytes, "application/pdf", $"{result.Value.CertificateNumber}.pdf")
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).WithName("DownloadIssuedCertificatePdf");

        students.MapPut("/{id:guid}/photo", async (Guid id, UpdatePhotoRequest body, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new UpdateStudentPhotoCommand(id, body.PhotoUrl), ct);
            return result.IsSuccess
                ? Results.Ok(new { photoUrl = result.Value })
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:students.write").WithName("UpdateStudentPhoto");

        staff.MapPut("/{id:guid}/photo", async (Guid id, UpdatePhotoRequest body, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new UpdateStaffPhotoCommand(id, body.PhotoUrl), ct);
            return result.IsSuccess
                ? Results.Ok(new { photoUrl = result.Value })
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error.Type));
        }).RequireAuthorization("perm:staff.manage").WithName("UpdateStaffPhoto");

        var photos = endpoints.MapGroup("/api/v1/records/photos")
            .WithTags("Records - Photos");

        photos.MapPost("/upload", async (IFormFile file, School.SharedKernel.MultiTenancy.ITenantContext tenantContext, Microsoft.Extensions.Configuration.IConfiguration configuration, CancellationToken ct) =>
        {
            var tenantId = tenantContext.TenantId;
            if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
            {
                return Results.Problem("Tenant context missing.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (file is null || file.Length == 0)
            {
                return Results.Problem("File is empty.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (file.Length > 5 * 1024 * 1024)
            {
                return Results.Problem("Image exceeds 5 MB limit.", statusCode: StatusCodes.Status400BadRequest);
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp"))
            {
                return Results.Problem("Unsupported image type. Allowed: PNG, JPG, JPEG, WEBP.", statusCode: StatusCodes.Status400BadRequest);
            }

            await using var uploadStream = file.OpenReadStream();
            var header = new byte[12];
            var readLen = await uploadStream.ReadAsync(header.AsMemory(0, 12), ct);
            if (!HasValidImageSignature(ext, header.AsSpan(0, readLen)))
            {
                return Results.Problem("Uploaded image content does not match its extension.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (uploadStream.CanSeek)
            {
                uploadStream.Position = 0;
            }

            var uploadsRoot = configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
            var folder = Path.Combine(uploadsRoot, "photos", tenantId.Value.ToString("N"));
            Directory.CreateDirectory(folder);
            var storedName = $"{Guid.CreateVersion7():N}{ext}";
            var fullPath = Path.Combine(folder, storedName);

            await using var outStream = File.Create(fullPath);
            await uploadStream.CopyToAsync(outStream, ct);

            var url = $"/api/v1/records/photos/{tenantId.Value:N}/{storedName}";
            return Results.Ok(new { url, fileName = Path.GetFileName(file.FileName), size = file.Length });
        })
        .DisableAntiforgery()
        .RequireAuthorization("perm:students.write")
        .WithName("UploadProfilePhoto");

        photos.MapGet("/{bucket}/{fileName}", (
            string bucket,
            string fileName,
            School.SharedKernel.MultiTenancy.ITenantContext tenantContext,
            Microsoft.Extensions.Configuration.IConfiguration configuration) =>
        {
            if (!tenantContext.TenantId.HasValue ||
                !string.Equals(bucket, tenantContext.TenantId.Value.ToString("N"), StringComparison.OrdinalIgnoreCase))
            {
                return Results.NotFound();
            }

            var safeBucket = Path.GetFileName(bucket);
            var safeFile = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeBucket) || string.IsNullOrWhiteSpace(safeFile))
            {
                return Results.NotFound();
            }

            var uploadsRoot = configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
            var fullPath = Path.Combine(uploadsRoot, "photos", safeBucket, safeFile);
            if (!File.Exists(fullPath))
            {
                return Results.NotFound();
            }

            var contentType = Path.GetExtension(safeFile).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

            return Results.File(fullPath, contentType);
        }).RequireAuthorization("perm:students.read").WithName("GetProfilePhoto");

        return endpoints;
    }

    private static bool HasValidImageSignature(string ext, ReadOnlySpan<byte> header) => ext switch
    {
        ".png" => header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
        ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".webp" => header.Length >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                   header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
        _ => false
    };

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

public record AssignTeacherRequest(
    Guid SectionId,
    Guid? SubjectId = null,
    bool IsClassTeacher = false);

public record UpdatePhotoRequest(string PhotoUrl);

public record IssueStaffCredentialsRequest(string? TemporaryPassword = null);
public record ResetGuardianPinRequest(string? TemporaryPin = null);
public record IssueCertificateRequest(
    string Type,
    string ClassName,
    string Details,
    string? AcademicYear = null,
    string Language = "en",
    Guid OpId = default);

public record UpdateStaffRequest(
    string EmployeeCode,
    string FirstName,
    string LastName,
    string Email,
    string Mobile,
    string Role = "Teacher",
    string? Designation = null,
    string? PhotoUrl = null);

public record UpdateStudentRequest(
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    string Gender,
    Guid ClassRoomId,
    Guid SectionId,
    string? RollNumber,
    string? Address,
    string? PreviousSchool,
    string? PhotoUrl,
    bool IsActive = true,
    List<Guid>? ElectiveSubjectIds = null,
    Guid? AcademicYearId = null);

public record SetStudentElectivesRequest(
    List<Guid> SubjectIds,
    Guid? AcademicYearId = null);

public record BulkSectionElectivesRequest(
    Guid SubjectId,
    List<Guid> SelectedStudentIds,
    Guid? AcademicYearId = null);
