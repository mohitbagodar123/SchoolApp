namespace School.Tenancy.Contracts;

public record SchoolStructureLabelsDto(
    string ClassName,
    string SectionName,
    string AcademicYearName);

public interface ISchoolStructureDirectory
{
    Task<SchoolStructureLabelsDto?> GetLabelsAsync(
        Guid tenantId,
        Guid classRoomId,
        Guid sectionId,
        Guid academicYearId,
        CancellationToken cancellationToken = default);
}
