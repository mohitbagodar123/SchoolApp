namespace School.Attendance.Contracts.DTOs;

public record AttendanceEntryDto(
    Guid Id,
    Guid SessionId,
    Guid StudentId,
    string Status,
    string? Remarks,
    DateTimeOffset ClientMarkedAt,
    long SyncSeq);

public record AttendanceSessionDto(
    Guid Id,
    Guid AcademicYearId,
    Guid SectionId,
    DateOnly Date,
    int? Period,
    Guid TakenByStaffId,
    string Status,
    DateTimeOffset? SubmittedAt,
    Guid? SubmittedByUserId,
    List<AttendanceEntryDto> Entries);

public record AttendanceAuditDto(
    Guid Id,
    Guid EntryId,
    Guid SessionId,
    Guid StudentId,
    string? OldStatus,
    string NewStatus,
    Guid ChangedByUserId,
    string ChangedByRole,
    string Reason,
    Guid? ClientOpId,
    DateTimeOffset CreatedAt);

public record AttendanceEditRequestDto(
    Guid Id,
    Guid SessionId,
    Guid EntryId,
    Guid StudentId,
    string ProposedStatus,
    string Reason,
    string Status,
    Guid RequestedByUserId,
    Guid? DecidedByUserId,
    DateTimeOffset? DecidedAt,
    string? DecisionNotes,
    DateTimeOffset CreatedAt);

public record StudentAttendanceHistoryItemDto(
    Guid SessionId,
    DateOnly Date,
    int? Period,
    string Status,
    string? Remarks);

public record StudentAttendanceSummaryDto(
    Guid StudentId,
    int TotalSessions,
    int PresentCount,
    int AbsentCount,
    int LateCount,
    int HalfDayCount,
    int ExcusedCount,
    double AttendancePercentage,
    List<StudentAttendanceHistoryItemDto> RecentHistory);

public record StudentAttendanceStatDto(
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    int TotalSessions,
    int PresentCount,
    int AbsentCount,
    int LateCount,
    int HalfDayCount,
    double AttendancePercentage);

public record ClassAttendanceReportDto(
    Guid SectionId,
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalSessions,
    double AverageAttendancePercentage,
    List<StudentAttendanceStatDto> Students);

public record DefaulterStudentDto(
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    Guid SectionId,
    string SectionName,
    int TotalSessions,
    int AttendedSessions,
    double AttendancePercentage);

public record MissingAttendanceSectionDto(
    Guid SectionId,
    string SectionName,
    string ClassName,
    Guid? ClassTeacherId,
    string? ClassTeacherName,
    DateOnly Date,
    int? Period);

public record DailyAttendanceSummaryDto(
    int TotalStudents,
    int PresentCount,
    int AbsentCount,
    double AttendancePercentage);

public record DailyAttendanceTrendPointDto(
    DateOnly Date,
    string DayLabel,
    int TotalStudents,
    int PresentCount,
    double AttendancePercentage);

// Offline Sync Protocol DTOs
public record SyncPushOperationDto(
    Guid OpId,
    string EntityType,
    string Action,
    DateTimeOffset ClientTimestamp,
    System.Text.Json.JsonElement Payload);

public record SyncPushRequestDto(
    Guid? ClientId,
    string? ClientVersion,
    List<SyncPushOperationDto> Operations);

public record SyncPushItemResultDto(
    Guid OpId,
    string Status,
    long? ServerSyncSeq,
    string? ErrorCode,
    string? ErrorMessage,
    object? ConflictState);

public record SyncPushResponseDto(
    Guid BatchId,
    DateTimeOffset ServerTime,
    List<SyncPushItemResultDto> Results);

public record SyncPullResponseDto<T>(
    string Scope,
    long Cursor,
    long NextCursor,
    bool HasMore,
    bool FullResyncRequired,
    DateTimeOffset ServerTime,
    List<T> Items);

public record LeaveRequestDto(
    Guid Id,
    Guid StudentId,
    Guid SectionId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Category,
    string Reason,
    string? AttachmentUrl,
    string Status,
    Guid RequestedByUserId,
    Guid? DecidedByUserId,
    DateTimeOffset? DecidedAt,
    string? DecisionNotes,
    DateTimeOffset CreatedAt);
