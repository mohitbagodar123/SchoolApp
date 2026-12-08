namespace School.Records.Contracts;

public record StudentImportRowDto(
    string AdmissionNumber,
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    string Gender,
    Guid ClassRoomId,
    Guid SectionId,
    string? RollNumber,
    string? Address,
    string? GuardianMobile,
    string? GuardianName,
    string? GuardianRelationship);

public record StaffImportRowDto(
    string EmployeeCode,
    string FirstName,
    string LastName,
    string Email,
    string Mobile,
    string Role,
    string? Designation);

public record GuardianImportRowDto(
    string Mobile,
    string FirstName,
    string LastName,
    string? Email,
    string? Address);

public record ImportedStaffInfo(
    Guid StaffId,
    string FullName,
    string Email,
    string Mobile,
    string Role);

public record ImportedGuardianInfo(
    Guid GuardianId,
    string FullName,
    string Mobile,
    string? Email);

public record ImportApplyResultDto(
    int CreatedCount,
    int UpdatedCount,
    IReadOnlyList<ImportedStaffInfo>? Staff = null,
    IReadOnlyList<ImportedGuardianInfo>? Guardians = null);

public interface IRecordsImportService
{
    Task<ImportApplyResultDto> ImportStudentsAsync(
        Guid tenantId,
        IReadOnlyList<StudentImportRowDto> rows,
        CancellationToken cancellationToken = default);

    Task<ImportApplyResultDto> ImportStaffAsync(
        Guid tenantId,
        IReadOnlyList<StaffImportRowDto> rows,
        CancellationToken cancellationToken = default);

    Task<ImportApplyResultDto> ImportGuardiansAsync(
        Guid tenantId,
        IReadOnlyList<GuardianImportRowDto> rows,
        CancellationToken cancellationToken = default);
}
