namespace School.Tenancy.Contracts.DTOs;

public record SchoolDto(
    Guid Id,
    string Name,
    string Code,
    string Board,
    string TimeZone,
    List<string> Languages,
    string Status,
    string? SuspensionReason,
    int MaxStudents,
    string ContactEmail,
    string ContactMobile,
    DateTimeOffset CreatedAt,
    string PaymentMode = "None",
    string PaymentStatus = "Pending",
    string SubscriptionPlan = "Standard",
    string BillingCycle = "Annual",
    decimal SubscriptionAmount = 0m,
    DateOnly? LastPaymentDate = null,
    DateOnly? NextDueDate = null,
    string? PaymentReference = null,
    string? BillingNotes = null);

public record SchoolPaymentDto(
    Guid Id,
    Guid SchoolId,
    decimal Amount,
    string PaymentMode,
    string PaymentStatus,
    DateOnly PaidOn,
    string? PeriodLabel,
    string? ReferenceNumber,
    string? Notes,
    Guid? RecordedByUserId,
    DateTimeOffset CreatedAt);

public record OnboardSchoolResultDto(
    SchoolDto School,
    string PrincipalEmail,
    string PrincipalMobile,
    string TemporaryPassword);

public record SchoolSettingsDto(
    Guid TenantId,
    string AttendanceMode,
    TimeSpan CutOffTime,
    string GradingScheme,
    List<string> SupportedLanguages);

public record AcademicTermDto(
    Guid Id,
    Guid AcademicYearId,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate);

public record AcademicYearDto(
    Guid Id,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsCurrent,
    List<AcademicTermDto> Terms);

public record SectionDto(
    Guid Id,
    Guid ClassRoomId,
    string Name,
    string? RoomNumber,
    int Capacity);

public record ClassRoomDto(
    Guid Id,
    string Name,
    int DisplayOrder,
    List<SectionDto> Sections);

public record SubjectDto(
    Guid Id,
    string Name,
    string Code,
    bool IsElective);

public record ClassSubjectDto(
    Guid Id,
    Guid ClassRoomId,
    Guid SubjectId,
    string SubjectName,
    string SubjectCode,
    bool IsElective,
    int DisplayOrder);

public record ImportRowErrorDto(
    Guid Id,
    int RowNumber,
    string ColumnName,
    string ErrorCode,
    string ErrorMessage,
    string? RawValue);

public record ProvisionedCredentialDto(
    string Role,
    string Name,
    string Identifier,
    string TemporarySecret,
    bool MustChangeOnFirstLogin);

public record CommitImportResultDto(
    Guid ImportJobId,
    int CreatedCount,
    int UpdatedCount,
    List<ProvisionedCredentialDto> ProvisionedCredentials);

public record ImportJobDto(
    Guid Id,
    string Type,
    string Status,
    string FileName,
    int TotalRows,
    int ProcessedRows,
    int SuccessRows,
    int ErrorRows,
    bool IsDryRun,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    List<ImportRowErrorDto> Errors,
    List<ProvisionedCredentialDto>? ProvisionedCredentials = null);

public record StaffAttendanceSettingsDto(
    Guid TenantId,
    double? CampusLatitude,
    double? CampusLongitude,
    int GeofenceRadiusMeters,
    bool RequireStaffCheckOut,
    TimeSpan StaffCheckInTime,
    int GracePeriodMinutes,
    TimeSpan HalfDayCutOffTime,
    int LatesPerHalfDayDeduction,
    string PayrollDayBasis,
    List<DayOfWeek> WeeklyOffDays);
