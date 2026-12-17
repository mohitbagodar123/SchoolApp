using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Records.Application.Commands.Students;
using School.Records.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using Xunit;

namespace School.Records.Tests;

public class StudentProfileTests
{
    private static (RecordsDbContext db, Guid tenantId) CreateDbContext()
    {
        var tenantId = Guid.CreateVersion7();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var options = new DbContextOptionsBuilder<RecordsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var db = new RecordsDbContext(options, tenantContext);
        return (db, tenantId);
    }

    [Fact]
    public async Task CreateStudent_WithUniqueAdmissionNumber_ShouldSucceedAndCreateEnrollment()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var handler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);

        var classId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();
        var yearId = Guid.CreateVersion7();

        var command = new CreateStudentCommand(
            AdmissionNumber: "ADM-2026-001",
            FirstName: "Aarav",
            LastName: "Sharma",
            DateOfBirth: new DateOnly(2015, 6, 15),
            Gender: "Male",
            ClassRoomId: classId,
            SectionId: sectionId,
            AcademicYearId: yearId,
            RollNumber: "12",
            Address: "Delhi, India",
            PreviousSchool: "Bal Bharati School",
            PhotoUrl: null);

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AdmissionNumber.Should().Be("ADM-2026-001");
        result.Value.FullName.Should().Be("Aarav Sharma");
        result.Value.IsActive.Should().BeTrue();

        var savedStudent = await db.Students.Include(s => s.Enrollments).FirstOrDefaultAsync(s => s.Id == result.Value.Id);
        savedStudent.Should().NotBeNull();
        savedStudent!.Enrollments.Should().HaveCount(1);
        savedStudent.Enrollments.First().AcademicYearId.Should().Be(yearId);
        savedStudent.Enrollments.First().Status.Should().Be("Active");
    }

    [Fact]
    public async Task CreateStudent_WithDuplicateAdmissionNumber_ShouldFailWithConflict()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var handler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);
        var classId = Guid.CreateVersion7();
        var sectionId = Guid.CreateVersion7();

        var command = new CreateStudentCommand(
            AdmissionNumber: "ADM-2026-001",
            FirstName: "Aarav",
            LastName: "Sharma",
            DateOfBirth: new DateOnly(2015, 6, 15),
            Gender: "Male",
            ClassRoomId: classId,
            SectionId: sectionId,
            AcademicYearId: null,
            RollNumber: null,
            Address: null,
            PreviousSchool: null,
            PhotoUrl: null);

        // Act - Call twice
        await handler.HandleAsync(command);
        var duplicateResult = await handler.HandleAsync(command);

        // Assert - STU-001
        duplicateResult.IsFailure.Should().BeTrue();
        duplicateResult.Error.Code.Should().Be("ADMISSION_NO_EXISTS");
    }

    [Fact]
    public async Task SoftDeleteStudent_ShouldMarkInactiveAndSetDeletedAt()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var createHandler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);
        var deleteHandler = new SoftDeleteStudentCommandHandler(db, tenantContext, NullLogger<SoftDeleteStudentCommandHandler>.Instance);

        var studentResult = await createHandler.HandleAsync(new CreateStudentCommand(
            "ADM-2026-099", "Vivaan", "Gupta", new DateOnly(2016, 2, 10), "Male",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, null, null, null, null));

        // Act - Soft Delete per STU-007
        var deleteResult = await deleteHandler.HandleAsync(new SoftDeleteStudentCommand(studentResult.Value.Id));

        // Assert
        deleteResult.IsSuccess.Should().BeTrue();

        var deleted = await db.Students.FindAsync(studentResult.Value.Id);
        deleted.Should().NotBeNull();
        deleted!.IsActive.Should().BeFalse();
        deleted.DeletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateStudent_ShouldUpdateProfileEnrollmentAndElectives()
    {
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var yearId = Guid.CreateVersion7();
        var oldClassId = Guid.CreateVersion7();
        var oldSectionId = Guid.CreateVersion7();
        var newClassId = Guid.CreateVersion7();
        var newSectionId = Guid.CreateVersion7();
        var electiveId = Guid.CreateVersion7();

        var createHandler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);
        var created = await createHandler.HandleAsync(new CreateStudentCommand(
            "ADM-2026-200", "Riya", "Sen", new DateOnly(2012, 5, 14), "Female",
            oldClassId, oldSectionId, yearId, "12", "Old Addr", null, null));

        var updateHandler = new UpdateStudentCommandHandler(db, tenantContext, NullLogger<UpdateStudentCommandHandler>.Instance);
        var updated = await updateHandler.HandleAsync(new UpdateStudentCommand(
            created.Value.Id,
            "Riya",
            "Sharma",
            new DateOnly(2012, 5, 14),
            "Female",
            newClassId,
            newSectionId,
            "15",
            "New Addr",
            "Previous Public School",
            null,
            true,
            [electiveId],
            yearId));

        updated.IsSuccess.Should().BeTrue();
        updated.Value.FullName.Should().Be("Riya Sharma");
        updated.Value.ClassRoomId.Should().Be(newClassId);
        updated.Value.SectionId.Should().Be(newSectionId);
        updated.Value.RollNumber.Should().Be("15");

        var enrollment = db.StudentEnrollments.Single(e => e.StudentId == created.Value.Id);
        enrollment.ClassRoomId.Should().Be(newClassId);
        enrollment.SectionId.Should().Be(newSectionId);

        var electives = db.StudentElectives.Where(e => e.StudentId == created.Value.Id).ToList();
        electives.Should().ContainSingle(e => e.SubjectId == electiveId);
    }
}
