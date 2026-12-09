using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using School.Academics.Application.Commands;
using School.Academics.Application.Commands.Timetable;
using School.Academics.Application.Queries;
using School.Academics.Application.Queries.AdmitCards;
using School.Academics.Application.Queries.ReportCards;
using School.Academics.Application.Queries.Timetable;
using School.Academics.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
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
        }).RequireAuthorization("perm:exams.manage").WithName("CreateExam");

        academics.MapPost("/exams/{id:guid}/subjects", async (Guid id, AddSubjectRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new AddExamSubjectCommand(id, req.SubjectId, req.ClassRoomId, req.MaxMarks, req.PassingMarks, req.Weightage, req.DisplayOrder, req.ExamDate, req.StartTime, req.EndTime, req.RoomNumber);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/exams/{id}/subjects/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:exams.manage").WithName("AddExamSubject");

        academics.MapPut("/exams/{id:guid}/subjects/{examSubjectId:guid}", async (Guid id, Guid examSubjectId, AddSubjectRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new UpdateExamSubjectCommand(id, examSubjectId, req.SubjectId, req.ClassRoomId, req.MaxMarks, req.PassingMarks, req.Weightage, req.DisplayOrder, req.ExamDate, req.StartTime, req.EndTime, req.RoomNumber);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:exams.manage").WithName("UpdateExamSubject");

        academics.MapDelete("/exams/{id:guid}/subjects/{examSubjectId:guid}", async (Guid id, Guid examSubjectId, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DeleteExamSubjectCommand(id, examSubjectId), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:exams.manage").WithName("DeleteExamSubject");

        // Grade Scales
        academics.MapPost("/grade-scales", async (CreateOrUpdateGradeScaleCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:exams.manage").WithName("CreateOrUpdateGradeScale");

        // Mark Sheets
        academics.MapGet("/mark-sheets", async (Guid examSubjectId, Guid sectionId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetOrCreateMarkSheetQuery(examSubjectId, sectionId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:marks.read").WithName("GetMarkSheet");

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
        }).RequireAuthorization("perm:marks.enter").WithName("UpdateMarkSheetEntries");

        // ACA-004: Workflow transitions
        academics.MapPost("/mark-sheets/{id:guid}/submit", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SubmitMarkSheetCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:marks.submit").WithName("SubmitMarkSheet");

        academics.MapPost("/mark-sheets/{id:guid}/approve", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ApproveMarkSheetCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:marks.approve").WithName("ApproveMarkSheet");

        academics.MapPost("/mark-sheets/{id:guid}/publish", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new PublishMarkSheetCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:marks.publish").WithName("PublishMarkSheet");

        // ACA-005: Admin reopen
        academics.MapPost("/mark-sheets/{id:guid}/reopen", async (Guid id, ReopenMarkSheetRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ReopenMarkSheetCommand(id, req.Reason), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:marks.reopen").WithName("ReopenMarkSheet");

        // Student results & trends (ACA-011)
        academics.MapGet("/students/{id:guid}/results", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentResultsQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:reportcards.read").WithName("GetStudentResults");

        // Report Cards (ACA-007, ACA-008, ACA-010)
        academics.MapGet("/report-cards", async (Guid studentId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetReportCardsQuery(studentId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:reportcards.read").WithName("GetReportCards");

        academics.MapPost("/report-cards/generate", async (GenerateReportCardsRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new GenerateReportCardsCommand(req.ExamId, req.SectionId, req.Language ?? "en"), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:marks.publish").WithName("GenerateReportCards");

        academics.MapGet("/report-cards/{id:guid}/download", async (Guid id, string? lang, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetReportCardDownloadQuery(id, lang ?? "en"), ct);
            return result.IsSuccess
                ? Results.File(result.Value.FileBytes, "application/pdf", result.Value.FileName)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:reportcards.read").WithName("DownloadReportCard");

        academics.MapPost("/report-cards/{id:guid}/read", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new MarkReportCardReadCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(new { read = true })
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:reportcards.read").WithName("MarkReportCardRead");

        academics.MapGet("/report-cards/data", async (Guid examId, Guid sectionId, Guid? studentId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSectionReportCardsDataQuery(examId, sectionId, studentId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:reportcards.read").WithName("GetSectionReportCardsData");

        academics.MapGet("/report-cards/download-pdf", async (Guid examId, Guid sectionId, Guid? studentId, string? lang, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new DownloadSectionReportCardsPdfQuery(examId, sectionId, studentId, lang ?? "en"), ct);
            return result.IsSuccess
                ? Results.File(result.Value.FileBytes, "application/pdf", result.Value.FileName)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:reportcards.read").WithName("DownloadSectionReportCardsPdf");

        // HW-001 to HW-004: Digital Homework & Daily Class Diary
        academics.MapPost("/homework", async (PublishHomeworkRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new PublishHomeworkCommand(req.SectionId, req.SubjectId, req.SubjectName, req.Title, req.Instructions, req.AssignedDate, req.DueDate, req.AttachmentUrl),
                ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/homework/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:academics.homework.publish").WithName("PublishHomework");

        academics.MapGet("/homework", async (Guid? sectionId, Guid? subjectId, DateOnly? fromDate, DateOnly? toDate, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetHomeworkQuery(sectionId, subjectId, fromDate, toDate), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:academics.homework.read").WithName("GetHomework");

        academics.MapPut("/homework/{id:guid}/completions", async (Guid id, MarkHomeworkCompletionRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new MarkHomeworkCompletionCommand(id, req.Completions), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:academics.homework.publish").WithName("MarkHomeworkCompletions");

        academics.MapPost("/homework/attachments", async (IFormFile file, ITenantContext tenantContext, IConfiguration configuration, CancellationToken ct) =>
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

            if (file.Length > 10 * 1024 * 1024)
            {
                return Results.Problem("File exceeds 10 MB limit.", statusCode: StatusCodes.Status400BadRequest);
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowedExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".png", ".jpg", ".jpeg", ".doc", ".docx" };
            if (!allowedExts.Contains(ext))
            {
                return Results.Problem("Unsupported file type. Allowed: PDF, PNG, JPG, DOC, DOCX.", statusCode: StatusCodes.Status400BadRequest);
            }

            await using var uploadStream = file.OpenReadStream();
            var header = new byte[8];
            var readLen = await uploadStream.ReadAsync(header.AsMemory(0, 8), ct).ConfigureAwait(false);
            if (!HasValidFileSignature(ext, header.AsSpan(0, readLen)))
            {
                return Results.Problem("Uploaded file content does not match its declared extension.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (uploadStream.CanSeek)
            {
                uploadStream.Position = 0;
            }

            var uploadsRoot = configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
            var folder = Path.Combine(uploadsRoot, "homework", tenantId.Value.ToString("N"));
            Directory.CreateDirectory(folder);
            var storedName = $"{Guid.CreateVersion7():N}{ext}";
            var fullPath = Path.Combine(folder, storedName);

            await using var outStream = File.Create(fullPath);
            await uploadStream.CopyToAsync(outStream, ct).ConfigureAwait(false);

            var url = $"/api/v1/homework/attachments/{tenantId.Value}/{storedName}";
            return Results.Ok(new { url, fileName = Path.GetFileName(file.FileName), size = file.Length });
        })
        .DisableAntiforgery()
        .RequireAuthorization("perm:academics.homework.publish")
        .WithName("UploadHomeworkAttachment");

        academics.MapGet("/homework/attachments/{tenantId:guid}/{fileName}", (Guid tenantId, string fileName, ITenantContext tenantContext, IConfiguration configuration) =>
        {
            if (!tenantContext.TenantId.HasValue || tenantContext.TenantId.Value != tenantId)
            {
                return Results.Forbid();
            }

            var safeName = Path.GetFileName(fileName);
            var uploadsRoot = configuration["Storage:LocalUploadsPath"] ?? Path.Combine(AppContext.BaseDirectory, "uploads");
            var baseFolder = Path.GetFullPath(Path.Combine(uploadsRoot, "homework", tenantId.ToString("N")));
            if (!baseFolder.EndsWith(Path.DirectorySeparatorChar))
            {
                baseFolder += Path.DirectorySeparatorChar;
            }

            var fullPath = Path.GetFullPath(Path.Combine(baseFolder, safeName));
            if (!fullPath.StartsWith(baseFolder, StringComparison.OrdinalIgnoreCase))
            {
                return Results.Forbid();
            }

            if (!File.Exists(fullPath))
            {
                return Results.NotFound();
            }

            var contentType = Path.GetExtension(safeName).ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                _ => "application/octet-stream"
            };
            return Results.File(fullPath, contentType, safeName);
        })
        .RequireAuthorization("perm:academics.homework.read")
        .WithName("DownloadHomeworkAttachment");

        // Timetable & Substitution
        var timetable = endpoints.MapGroup("/api/v1/academics/timetable")
            .WithTags("Academics - Timetable & Proxy Substitution")
            .RequireAuthorization();

        timetable.MapGet("/sections/{sectionId:guid}", async (Guid sectionId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSectionTimetableQuery(sectionId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetSectionTimetable");

        timetable.MapPost("/slots", async (UpsertTimetableSlotCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:school.manage").WithName("UpsertTimetableSlot");

        timetable.MapDelete("/slots/{id:guid}", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DeleteTimetableSlotCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:school.manage").WithName("DeleteTimetableSlot");

        timetable.MapGet("/teachers/{staffId:guid}", async (Guid staffId, DayOfWeek? dayOfWeek, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetTeacherScheduleQuery(staffId, dayOfWeek), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetTeacherSchedule");

        timetable.MapGet("/substitutes/available", async (DateOnly date, int periodNumber, Guid sectionId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetAvailableSubstitutesQuery(date, periodNumber, sectionId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetAvailableSubstitutes");

        timetable.MapGet("/substitutions", async (DateOnly? date, Guid? sectionId, Guid? staffId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSubstitutionsQuery(date, sectionId, staffId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetSubstitutions");

        timetable.MapPost("/substitutions", async (AssignTeacherSubstitutionCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/academics/timetable/substitutions/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:school.manage").WithName("AssignTeacherSubstitution");

        timetable.MapPost("/substitutions/{id:guid}/cancel", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new CancelTeacherSubstitutionCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:school.manage").WithName("CancelTeacherSubstitution");

        timetable.MapGet("/schedules", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetTimetableSchedulesQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetTimetableSchedules");

        timetable.MapPost("/schedules", async (UpsertTimetableScheduleCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:school.manage").WithName("UpsertTimetableSchedule");

        timetable.MapPost("/schedules/{id:guid}/activate", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new ActivateTimetableScheduleCommand(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:school.manage").WithName("ActivateTimetableSchedule");

        timetable.MapDelete("/schedules/{id:guid}", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DeleteTimetableScheduleCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:school.manage").WithName("DeleteTimetableSchedule");

        // Admit Cards & Student ID Cards
        var admitCards = endpoints.MapGroup("/api/v1/academics/admit-cards")
            .WithTags("AdmitCards")
            .RequireAuthorization("perm:students.read");

        admitCards.MapGet("/data", async (Guid examId, Guid sectionId, Guid? studentId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetAdmitCardDataQuery(examId, sectionId, studentId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetAdmitCardData");

        admitCards.MapGet("/download", async (Guid examId, Guid sectionId, Guid? studentId, string? lang, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new DownloadAdmitCardsPdfQuery(examId, sectionId, studentId, lang ?? "en"), ct);
            return result.IsSuccess
                ? Results.File(result.Value.FileBytes, "application/pdf", result.Value.FileName)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("DownloadAdmitCardsPdf");

        var idCards = endpoints.MapGroup("/api/v1/academics/id-cards")
            .WithTags("StudentIdCards")
            .RequireAuthorization("perm:students.read");

        idCards.MapGet("/data", async (Guid sectionId, Guid? studentId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentIdCardsDataQuery(sectionId, studentId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetStudentIdCardsData");

        idCards.MapGet("/download", async (Guid sectionId, Guid? studentId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new DownloadStudentIdCardsPdfQuery(sectionId, studentId), ct);
            return result.IsSuccess
                ? Results.File(result.Value.FileBytes, "application/pdf", result.Value.FileName)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("DownloadStudentIdCardsPdf");

        // Session-End Readiness, Annual Summary, Bulk Report Cards & Timetable Clone
        var session = endpoints.MapGroup("/api/v1/academics/session")
            .WithTags("Academics - Session Closeout")
            .RequireAuthorization();

        session.MapGet("/readiness", async (Guid academicYearId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSessionReadinessQuery(academicYearId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:students.read").WithName("GetSessionReadiness");

        session.MapGet("/annual-summary", async (Guid academicYearId, Guid sectionId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetClassAnnualSummaryQuery(academicYearId, sectionId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:students.read").WithName("GetClassAnnualSummary");

        session.MapPost("/report-cards/bulk", async (BulkPublishSessionReportCardsCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:marks.publish").WithName("BulkPublishSessionReportCards");

        session.MapPost("/timetable/clone", async (CloneTimetableToYearCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:school.manage").WithName("CloneTimetableToYear");

        return endpoints;
    }

    private static bool HasValidFileSignature(string ext, ReadOnlySpan<byte> header) => ext switch
    {
        ".pdf" => header.Length >= 4 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46, // %PDF
        ".png" => header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
        ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".doc" => header.Length >= 4 && header[0] == 0xD0 && header[1] == 0xCF && header[2] == 0x11 && header[3] == 0xE0,
        ".docx" => header.Length >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04,
        _ => false
    };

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
    int DisplayOrder = 0,
    DateOnly? ExamDate = null,
    string? StartTime = null,
    string? EndTime = null,
    string? RoomNumber = null);

public record UpdateEntriesRequest(
    List<MarksBulkUpdateItemDto> Entries);

public record ReopenMarkSheetRequest(
    string Reason);

public record GenerateReportCardsRequest(
    Guid ExamId,
    Guid SectionId,
    string? Language);

public record PublishHomeworkRequest(
    Guid SectionId,
    Guid SubjectId,
    string SubjectName,
    string Title,
    string Instructions,
    DateOnly AssignedDate,
    DateOnly DueDate,
    string? AttachmentUrl);

public record MarkHomeworkCompletionRequest(
    List<HomeworkCompletionItemDto> Completions);
