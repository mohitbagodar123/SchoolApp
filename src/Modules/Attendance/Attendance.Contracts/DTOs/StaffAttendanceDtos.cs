namespace School.Attendance.Contracts.DTOs;

public record StaffAttendanceRecordDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    string EmployeeCode,
    string Role,
    DateOnly Date,
    string Status,
    string VerificationStatus,
    DateTimeOffset? CheckInAt,
    double? CheckInDistanceMeters,
    bool IsCheckInOffline,
    DateTimeOffset? CheckOutAt,
    double? CheckOutDistanceMeters,
    string? OverrideReason);

public record StaffCheckInResponseDto(
    StaffAttendanceRecordDto Record,
    bool IsInsideGeofence,
    double? DistanceMeters,
    int AllowedRadiusMeters,
    string Message);

public record StaffPresenceBoardItemDto(
    Guid StaffId,
    string EmployeeCode,
    string FullName,
    string Role,
    string? Designation,
    string Status,
    string VerificationStatus,
    DateTimeOffset? CheckInAt,
    DateTimeOffset? CheckOutAt,
    double? DistanceMeters,
    bool IsOffline,
    string? OverrideReason,
    string? PhotoUrl = null);

public record StaffPresenceBoardDto(
    DateOnly Date,
    int TotalStaff,
    int PresentCount,
    int LateCount,
    int HalfDayCount,
    int OnLeaveCount,
    int AbsentCount,
    int PendingReviewCount,
    List<StaffPresenceBoardItemDto> Staff);

public record StaffOverrideRequestDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    string EmployeeCode,
    DateOnly Date,
    string RequestType,
    string Reason,
    double? CapturedLat,
    double? CapturedLng,
    double? DistanceMeters,
    string Status,
    DateTimeOffset CreatedAt,
    string? DecisionNotes);

public record StaffLeaveRequestDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    string EmployeeCode,
    DateOnly StartDate,
    DateOnly EndDate,
    string LeaveType,
    bool IsHalfDay,
    decimal Days,
    string Reason,
    string Status,
    DateTimeOffset CreatedAt,
    string? DecisionNotes);

public record StaffLeaveBalanceDto(
    Guid StaffId,
    int Year,
    string LeaveType,
    decimal AllocatedDays,
    decimal UsedDays,
    decimal RemainingDays);

public record SchoolHolidayDto(
    Guid Id,
    DateOnly Date,
    string Name,
    bool IsPaidHoliday);

public record SchoolEventDto(
    Guid Id,
    string Title,
    string? Description,
    DateOnly StartDate,
    DateOnly EndDate,
    string Category,
    string Audience);

public record SchoolCalendarItemDto(
    Guid Id,
    string ItemType,
    string Title,
    string? Description,
    DateOnly StartDate,
    DateOnly EndDate,
    string Category,
    string Audience,
    bool IsPaidHoliday);

public record StaffMonthlyAttendanceSummaryDto(
    Guid StaffId,
    int CalendarDays,
    int WorkingDays,
    int PresentDays,
    int LateCount,
    int HalfDays,
    decimal PaidLeaveDays,
    decimal UnpaidLeaveDays,
    int AbsentDays,
    int OnDutyDays,
    int PendingVerificationDays);
