namespace School.Records.Contracts.DTOs;

public record StudentSummaryDto(
    Guid Id,
    string AdmissionNumber,
    string FirstName,
    string LastName,
    string FullName,
    Guid ClassRoomId,
    Guid SectionId,
    string? RollNumber,
    string? PhotoUrl,
    bool IsActive);

public record StudentDetailDto(
    Guid Id,
    string AdmissionNumber,
    string FirstName,
    string LastName,
    string FullName,
    DateOnly DateOfBirth,
    string Gender,
    Guid ClassRoomId,
    Guid SectionId,
    string? RollNumber,
    string? PhotoUrl,
    string? Address,
    string? PreviousSchool,
    bool IsActive,
    List<GuardianLinkDto> Guardians);

public record GuardianLinkDto(
    Guid GuardianId,
    string FullName,
    string Mobile,
    string Relationship,
    bool IsPrimaryContact,
    bool CanPickUp,
    string? OnboardingPin = null);

public record ParentCredentialsDto(
    string Mobile,
    string? TemporaryPin,
    bool MustChangePin,
    bool ExistingAccountLinked);

public record LinkedStudentDto(
    Guid StudentId,
    string AdmissionNumber,
    string FullName,
    Guid ClassRoomId,
    Guid SectionId,
    string? RollNumber,
    string Relationship,
    bool IsPrimaryContact,
    bool HasConsent);

public record GuardianDto(
    Guid Id,
    string Mobile,
    string FirstName,
    string LastName,
    string FullName,
    string? Email,
    string? Address);

public record StaffCredentialsDto(
    string Email,
    string? TemporaryPassword,
    bool MustChangePassword,
    bool ExistingAccountLinked);

public record StaffDto(
    Guid Id,
    string EmployeeCode,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string Mobile,
    string Role,
    string? Designation,
    string? PhotoUrl = null,
    StaffCredentialsDto? Credentials = null);

public record StaffDetailDto(
    Guid Id,
    string EmployeeCode,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string Mobile,
    string Role,
    string? Designation,
    List<TeachingAssignmentDto> TeachingAssignments,
    string? PhotoUrl = null);

public record TeachingAssignmentDto(
    Guid Id,
    Guid StaffId,
    Guid SectionId,
    Guid? SubjectId,
    bool IsClassTeacher);

public record ConsentRecordDto(
    Guid Id,
    Guid StudentId,
    Guid GuardianId,
    string Purpose,
    string NoticeVersion,
    bool IsGranted,
    DateTimeOffset RecordedAt,
    DateTimeOffset? WithdrawnAt);
