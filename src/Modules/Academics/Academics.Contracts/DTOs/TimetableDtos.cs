namespace School.Academics.Contracts.DTOs;

public record TimetableSlotDto(
    Guid Id,
    Guid AcademicYearId,
    Guid ClassRoomId,
    Guid SectionId,
    DayOfWeek DayOfWeek,
    int PeriodNumber,
    string StartTime,
    string EndTime,
    Guid SubjectId,
    string SubjectName,
    string SubjectCode,
    Guid TeacherStaffId,
    string TeacherName,
    string? RoomNumber);

public record TeacherSubstitutionDto(
    Guid Id,
    DateOnly Date,
    Guid? TimetableSlotId,
    Guid SectionId,
    int PeriodNumber,
    string SubjectName,
    Guid OriginalTeacherStaffId,
    string OriginalTeacherName,
    Guid SubstituteTeacherStaffId,
    string SubstituteTeacherName,
    string Reason,
    string Status,
    DateTimeOffset CreatedAt);

public record AvailableSubstituteTeacherDto(
    Guid StaffId,
    string EmployeeCode,
    string FullName,
    string Designation,
    string Mobile,
    int TotalPeriodsToday,
    bool IsFree);

public record TimetablePeriodConfigDto(
    int PeriodNumber,
    string Label,
    string StartTime,
    string EndTime,
    string? BreakAfterLabel,
    string? BreakAfterStartTime,
    string? BreakAfterEndTime,
    bool IsLunchBreak);

public record TimetableScheduleProfileDto(
    Guid Id,
    string Name,
    string SessionType,
    bool IsActive,
    List<int> WorkingDays,
    List<TimetablePeriodConfigDto> Periods);
