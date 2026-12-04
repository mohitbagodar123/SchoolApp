using School.Attendance.Contracts.DTOs;

namespace School.Dashboard.Contracts.DTOs;

public record AttendanceSummaryDto(
    int TotalStudents,
    int PresentCount,
    int AbsentCount,
    double AttendancePercentage);

public record MarkSheetsPendingDto(
    int DraftCount,
    int SubmittedCount,
    int ApprovedCount);

public record DeliverySummaryDto(
    int TotalSent,
    int Delivered,
    int Failed,
    int Unread);

public record SchoolAdminDashboardDto(
    AttendanceSummaryDto AttendanceToday,
    List<MissingAttendanceSectionDto> MissingAttendanceSections,
    MarkSheetsPendingDto PendingMarkSheets,
    DeliverySummaryDto DeliveryStatsToday,
    int TotalActiveStudents,
    int TotalActiveTeachers);

public record TeacherAssignmentDto(
    Guid Id,
    Guid ClassRoomId,
    Guid SectionId,
    Guid? SubjectId,
    Guid TeacherUserId,
    bool IsClassTeacher);

public record AssignTeacherRequestDto(
    Guid ClassRoomId,
    Guid SectionId,
    Guid TeacherUserId,
    Guid? SubjectId = null,
    bool IsClassTeacher = false);

public record SubstituteGrantDto(
    Guid Id,
    Guid SectionId,
    Guid SubstituteTeacherUserId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason,
    bool IsActive);

public record CreateSubstituteGrantRequestDto(
    Guid SectionId,
    Guid SubstituteTeacherUserId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason);

public record PlatformSchoolSummaryDto(
    Guid SchoolId,
    string SchoolName,
    string Code,
    string Board,
    string Status,
    int StudentCount,
    int ActiveUserCount,
    int SmsUsedThisMonth,
    int SmsCap,
    DateTimeOffset? LastActivityAt);

public record PlatformOverviewDto(
    int TotalSchools,
    int ActiveSchools,
    int SuspendedSchools,
    int TotalStudents,
    int TotalSmsUsed);

public record UpdateSchoolLimitsRequestDto(
    int? MaxStudents = null,
    int? SmsMonthlyCap = null);

public record ResetPrincipalPasswordRequestDto(
    string? TemporaryPassword = null);

public record ResetPrincipalPasswordResultDto(
    Guid SchoolId,
    string PrincipalEmail,
    string PrincipalMobile,
    string TemporaryPassword);
