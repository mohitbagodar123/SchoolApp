using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Queries;
using School.Attendance.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Attendance.Api;

public static class AttendanceEndpoints
{
    public static IEndpointRouteBuilder MapAttendanceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var attendance = endpoints.MapGroup("/api/v1/attendance")
            .WithTags("Attendance")
            .RequireAuthorization();

        // ATT-001 & ATT-002: Get or create attendance session with roster defaulted to Present
        attendance.MapGet("/sessions", async (Guid sectionId, DateOnly date, int? period, Guid? academicYearId, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetOrCreateAttendanceSessionQuery(sectionId, date, period, academicYearId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.mark").WithName("GetOrCreateAttendanceSession");

        // ATT-002, ATT-008, ATT-011: Submit session entries
        attendance.MapPut("/sessions/{id:guid}", async (Guid id, SubmitSessionRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new SubmitAttendanceSessionCommand(id, req.Entries, req.OpId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.mark").WithName("SubmitAttendanceSession");

        // ATT-008, ATT-009, ATT-010: Update single entry (admin or teacher before cut-off)
        attendance.MapPatch("/entries/{id:guid}", async (Guid id, UpdateEntryRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new UpdateAttendanceEntryCommand(id, req.Status, req.Remarks, req.Reason, req.OpId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.mark").WithName("UpdateAttendanceEntry");

        // ATT-008: Request attendance edit after cut-off
        attendance.MapPost("/edit-requests", async (CreateEditRequestRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new CreateAttendanceEditRequestCommand(req.SessionId, req.EntryId, req.StudentId, req.ProposedStatus, req.Reason), ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/attendance/edit-requests/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.mark").WithName("CreateAttendanceEditRequest");

        // List edit requests
        attendance.MapGet("/edit-requests", async (string? status, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetAttendanceEditRequestsQuery(status), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.report").WithName("GetAttendanceEditRequests");

        // ATT-008 & ATT-009: Admin decides edit request
        attendance.MapPost("/edit-requests/{id:guid}/decision", async (Guid id, DecideEditRequestRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DecideAttendanceEditRequestCommand(id, req.IsApproved, req.DecisionNotes, req.Reason), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.edit.afterCutoff").WithName("DecideAttendanceEditRequest");

        // LV-001 to LV-003: Parent Leave Requests
        attendance.MapPost("/leave-requests", async (SubmitLeaveRequestRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new SubmitLeaveRequestCommand(req.StudentId, req.SectionId, req.StartDate, req.EndDate, req.Category, req.Reason, req.AttachmentUrl),
                ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/attendance/leave-requests/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.leave.request").WithName("SubmitLeaveRequest");

        attendance.MapGet("/leave-requests", async (Guid? studentId, Guid? sectionId, string? status, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetLeaveRequestsQuery(studentId, sectionId, status), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.read").WithName("GetLeaveRequests");

        attendance.MapPost("/leave-requests/{id:guid}/decision", async (Guid id, DecideLeaveRequestRequest req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DecideLeaveRequestCommand(id, req.IsApproved, req.DecisionNotes), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.leave.decide").WithName("DecideLeaveRequest");

        // ATT-016: Student attendance summary and recent history
        attendance.MapGet("/students/{id:guid}", async (Guid id, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStudentAttendanceHistoryQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.read").WithName("GetStudentAttendanceHistory");

        // ATT-015: Class attendance report
        attendance.MapGet("/reports/class", async (Guid sectionId, DateOnly startDate, DateOnly endDate, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetClassAttendanceReportQuery(sectionId, startDate, endDate), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.report").WithName("GetClassAttendanceReport");

        // ATT-015: Defaulters report (< 75% threshold)
        attendance.MapGet("/reports/defaulters", async (Guid? sectionId, double? threshold, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetDefaultersReportQuery(sectionId, threshold ?? 75.0), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.report").WithName("GetDefaultersReport");

        // ATT-014: Missing attendance submissions
        attendance.MapGet("/missing", async (DateOnly? date, int? period, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var result = await dispatcher.QueryAsync(new GetMissingAttendanceReportQuery(targetDate, period), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.report").WithName("GetMissingAttendance");

        // Offline Sync Endpoints
        var sync = endpoints.MapGroup("/api/v1/sync")
            .WithTags("Offline Sync")
            .RequireAuthorization();

        // ATT-004 to ATT-007: Batch sync push
        sync.MapPost("/push", async (SyncPushRequestDto req, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var command = new SyncPushCommand(req.ClientId, req.ClientVersion, req.Operations);
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.mark").WithName("SyncPush");

        // ATT-006: Sync pull change feed
        sync.MapGet("/pull", async (string? scope, long? cursor, int? limit, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new SyncPullQuery(scope ?? "attendance", cursor ?? 0, limit ?? 50), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:attendance.mark").WithName("SyncPull");

        // Staff Geofenced Attendance & Leave
        var staffAtt = endpoints.MapGroup("/api/v1/staff-attendance")
            .WithTags("Staff Attendance")
            .RequireAuthorization();

        staffAtt.MapPost("/check-in", async (StaffCheckInCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.self").WithName("StaffCheckIn");

        staffAtt.MapPost("/check-out", async (StaffCheckOutCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.self").WithName("StaffCheckOut");

        staffAtt.MapGet("/my/today", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetMyStaffAttendanceTodayQuery(), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.self").WithName("GetMyStaffAttendanceToday");

        staffAtt.MapGet("/my/history", async (int? year, int? month, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var now = DateTime.UtcNow;
            var result = await dispatcher.QueryAsync(new GetMyStaffAttendanceHistoryQuery(year ?? now.Year, month ?? now.Month), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.self").WithName("GetMyStaffAttendanceHistory");

        staffAtt.MapGet("/board", async (DateOnly? date, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var result = await dispatcher.QueryAsync(new GetDailyStaffPresenceBoardQuery(targetDate), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("GetDailyStaffPresenceBoard");

        staffAtt.MapPost("/manual", async (ManualMarkStaffAttendanceCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("ManualMarkStaffAttendance");

        staffAtt.MapPost("/overrides", async (SubmitStaffOverrideRequestCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/staff-attendance/overrides/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.self").WithName("SubmitStaffOverrideRequest");

        staffAtt.MapGet("/overrides", async (string? status, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStaffOverrideRequestsQuery(status), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("GetStaffOverrideRequests");

        staffAtt.MapPost("/overrides/{id:guid}/decide", async (Guid id, DecideStaffOverrideBody body, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DecideStaffOverrideRequestCommand(id, body.Approve, body.ApprovedStatus, body.Notes), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("DecideStaffOverrideRequest");

        staffAtt.MapPost("/leaves", async (SubmitStaffLeaveCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/staff-attendance/leaves/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.self").WithName("SubmitStaffLeave");

        staffAtt.MapGet("/leaves", async (string? status, bool? onlyMine, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetStaffLeaveRequestsQuery(status, onlyMine ?? false), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.self").WithName("GetStaffLeaveRequests");

        staffAtt.MapPost("/leaves/{id:guid}/decide", async (Guid id, DecideLeaveRequestRequest body, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DecideStaffLeaveCommand(id, body.IsApproved, body.DecisionNotes), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("DecideStaffLeave");

        staffAtt.MapGet("/holidays", async (int? year, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetSchoolHolidaysQuery(year ?? DateTime.UtcNow.Year), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetSchoolHolidays");

        staffAtt.MapPost("/holidays", async (UpsertSchoolHolidayCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/staff-attendance/holidays/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("UpsertSchoolHoliday");

        staffAtt.MapPost("/leave-balances/rollover", async (RolloverStaffLeaveBalancesCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("RolloverStaffLeaveBalances");

        var calendar = endpoints.MapGroup("/api/v1/calendar")
            .WithTags("School Calendar")
            .RequireAuthorization();

        calendar.MapGet("/", async (int? year, int? month, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            var targetYear = year ?? DateTime.UtcNow.Year;
            var result = await dispatcher.QueryAsync(new GetSchoolCalendarQuery(targetYear, month), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).WithName("GetSchoolCalendar");

        calendar.MapPost("/events", async (CreateSchoolEventCommand command, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/api/v1/calendar/events/{result.Value.Id}", result.Value)
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("CreateSchoolEvent");

        calendar.MapDelete("/events/{id:guid}", async (Guid id, ICommandDispatcher dispatcher, CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(new DeleteSchoolEventCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.Problem(result.Error.Description, statusCode: GetStatusCode(result.Error));
        }).RequireAuthorization("perm:staff_attendance.manage").WithName("DeleteSchoolEvent");

        return endpoints;
    }

    private static int GetStatusCode(Error error) => error.Code switch
    {
        "REASON_REQUIRED" => StatusCodes.Status422UnprocessableEntity,
        "ATTENDANCE_CUTOFF_PASSED" => StatusCodes.Status400BadRequest,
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

public record SubmitSessionRequest(
    List<SubmitAttendanceEntryItemDto> Entries,
    Guid? OpId);

public record UpdateEntryRequest(
    string Status,
    string? Remarks,
    string? Reason,
    Guid? OpId);

public record CreateEditRequestRequest(
    Guid SessionId,
    Guid EntryId,
    Guid StudentId,
    string ProposedStatus,
    string Reason);

public record DecideEditRequestRequest(
    bool IsApproved,
    string? DecisionNotes,
    string? Reason);

public record SubmitLeaveRequestRequest(
    Guid StudentId,
    Guid SectionId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Category,
    string Reason,
    string? AttachmentUrl);

public record DecideLeaveRequestRequest(
    bool IsApproved,
    string? DecisionNotes);

public record DecideStaffOverrideBody(
    bool Approve,
    string? ApprovedStatus,
    string? Notes);
