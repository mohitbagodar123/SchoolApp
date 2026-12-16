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
    DateTimeOffset? LastActivityAt,
    int MaxStudents = 1500,
    int StaffCount = 0,
    int ActiveUsers30d = 0,
    string? SuspensionReason = null,
    string ContactEmail = "",
    string ContactMobile = "",
    string PaymentMode = "None",
    string PaymentStatus = "Pending",
    string SubscriptionPlan = "Standard",
    string BillingCycle = "Annual",
    decimal SubscriptionAmount = 0m,
    DateOnly? LastPaymentDate = null,
    DateOnly? NextDueDate = null,
    string? PaymentReference = null,
    string? BillingNotes = null,
    bool IsPaymentOverdue = false);

public record PlatformOverviewDto(
    int TotalSchools,
    int ActiveSchools,
    int SuspendedSchools,
    int TotalStudents,
    int PaidSchools = 0,
    int PendingPaymentSchools = 0,
    int OverdueSchools = 0,
    int ActiveUsersLast30Days = 0,
    int LoginsLast24Hours = 0);

public record UpdateSchoolLimitsRequestDto(
    int? MaxStudents = null);

public record UpdateSchoolBillingRequestDto(
    string PaymentMode,
    string PaymentStatus,
    string SubscriptionPlan,
    string BillingCycle,
    decimal SubscriptionAmount,
    DateOnly? LastPaymentDate = null,
    DateOnly? NextDueDate = null,
    string? PaymentReference = null,
    string? BillingNotes = null);

public record RecordSchoolPaymentRequestDto(
    decimal Amount,
    string PaymentMode,
    string PaymentStatus,
    DateOnly PaidOn,
    string? PeriodLabel = null,
    string? ReferenceNumber = null,
    string? Notes = null,
    DateOnly? NextDueDate = null);

public record PlatformLoginEventDto(
    Guid Id,
    Guid SchoolId,
    string SchoolName,
    string SchoolCode,
    Guid? ActorUserId,
    string ActorLabel,
    string ActorRole,
    string Action,
    string? Platform,
    string? DeviceName,
    string? Reason,
    DateTimeOffset Timestamp);

public record ResetPrincipalPasswordRequestDto(
    string? TemporaryPassword = null);

public record ResetPrincipalPasswordResultDto(
    Guid SchoolId,
    string PrincipalEmail,
    string PrincipalMobile,
    string TemporaryPassword);

public record SchoolExpenseDto(
    Guid Id,
    string Title,
    string Category,
    decimal Amount,
    DateOnly ExpenseDate,
    string PaymentMode,
    string? VendorName,
    string? ReferenceNumber,
    string? Notes,
    bool IsVoided,
    DateTimeOffset? VoidedAt,
    string? VoidReason,
    DateTimeOffset CreatedAt);

public record RecordSchoolExpenseRequestDto(
    string Title,
    string Category,
    decimal Amount,
    DateOnly ExpenseDate,
    string PaymentMode,
    string? VendorName = null,
    string? ReferenceNumber = null,
    string? Notes = null);

public record VoidSchoolExpenseRequestDto(string? Reason = null);

public record MonthlyCashflowPointDto(
    int Year,
    int Month,
    string Label,
    decimal FeeCollected,
    decimal SalariesPaid,
    decimal OtherExpenses,
    decimal NetProfit);

public record ExpenseCategoryTotalDto(
    string Category,
    decimal TotalAmount,
    int Count);

public record PrincipalFinancialGrowthDto(
    string Period,
    DateOnly FromMonth,
    DateOnly ToMonth,
    decimal TotalFeeCollected,
    decimal TotalSalariesPaid,
    decimal TotalOtherExpenses,
    decimal NetProfit,
    decimal ProfitMarginPercent,
    List<MonthlyCashflowPointDto> MonthlySeries,
    List<ExpenseCategoryTotalDto> CategoryBreakdown);
