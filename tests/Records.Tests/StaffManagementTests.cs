using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Records.Application.Commands.Staff;
using School.Records.Application.Queries.Staff;
using School.Records.Contracts.DTOs;
using School.Records.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using Xunit;

namespace School.Records.Tests;

public class StaffManagementTests
{
    private static (RecordsDbContext db, Guid tenantId, TenantContext tenantContext) CreateInMemory()
    {
        var tenantId = Guid.CreateVersion7();
        var tc = new TenantContext();
        tc.SetTenantId(tenantId);

        var options = new DbContextOptionsBuilder<RecordsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var db = new RecordsDbContext(options, tc);
        return (db, tenantId, tc);
    }

    [Fact]
    public async Task CreateStaff_WithValidDetails_ShouldPersistAndReturnDto()
    {
        // Arrange
        var (db, tenantId, tenantContext) = CreateInMemory();
        var logger = NullLogger<CreateStaffCommandHandler>.Instance;
        var handler = new CreateStaffCommandHandler(db, tenantContext, logger);

        // Act
        var result = await handler.HandleAsync(new CreateStaffCommand(
            "EMP101",
            "Sunita",
            "Sharma",
            "sunita.sharma@dps.edu.in",
            "+919876543210",
            "Teacher",
            "Senior Mathematics Teacher"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.EmployeeCode.Should().Be("EMP101");
        result.Value.FullName.Should().Be("Sunita Sharma");
        result.Value.Role.Should().Be("Teacher");

        // Verify in DB
        var saved = await db.Staff.FirstOrDefaultAsync(s => s.Id == result.Value.Id);
        saved.Should().NotBeNull();
        saved!.TenantId.Should().Be(tenantId);
    }

    [Fact]
    public async Task CreateStaff_WithDuplicateEmployeeCode_ShouldReturnConflict()
    {
        // Arrange
        var (db, tenantId, tenantContext) = CreateInMemory();
        var logger = NullLogger<CreateStaffCommandHandler>.Instance;
        var handler = new CreateStaffCommandHandler(db, tenantContext, logger);

        await handler.HandleAsync(new CreateStaffCommand(
            "EMP101",
            "Sunita",
            "Sharma",
            "sunita.sharma@dps.edu.in",
            "+919876543210"));

        // Act: Try creating again with duplicate code
        var duplicateResult = await handler.HandleAsync(new CreateStaffCommand(
            "EMP101",
            "Rajesh",
            "Kumar",
            "rajesh.kumar@dps.edu.in",
            "+919876543211"));

        // Assert
        duplicateResult.IsSuccess.Should().BeFalse();
        duplicateResult.Error.Code.Should().Be("STAFF_CODE_EXISTS");
    }

    [Fact]
    public async Task AssignTeacher_ToSection_ShouldSucceed()
    {
        // Arrange
        var (db, tenantId, tenantContext) = CreateInMemory();
        var createLogger = NullLogger<CreateStaffCommandHandler>.Instance;
        var createHandler = new CreateStaffCommandHandler(db, tenantContext, createLogger);
        var staffResult = await createHandler.HandleAsync(new CreateStaffCommand(
            "EMP102",
            "Rajesh",
            "Kumar",
            "rajesh.kumar@dps.edu.in",
            "+919876543211"));

        var assignLogger = NullLogger<AssignTeacherCommandHandler>.Instance;
        var assignHandler = new AssignTeacherCommandHandler(db, tenantContext, assignLogger);
        var sectionId = Guid.CreateVersion7();
        var subjectId = Guid.CreateVersion7();

        // Act
        var assignResult = await assignHandler.HandleAsync(new AssignTeacherCommand(
            staffResult.Value.Id,
            sectionId,
            subjectId,
            IsClassTeacher: true));

        // Assert
        assignResult.IsSuccess.Should().BeTrue();
        assignResult.Value.StaffId.Should().Be(staffResult.Value.Id);
        assignResult.Value.SectionId.Should().Be(sectionId);
        assignResult.Value.IsClassTeacher.Should().BeTrue();
    }

    [Fact]
    public async Task GetStaffList_ShouldFilterByRole()
    {
        // Arrange
        var (db, tenantId, tenantContext) = CreateInMemory();
        var logger = NullLogger<CreateStaffCommandHandler>.Instance;
        var createHandler = new CreateStaffCommandHandler(db, tenantContext, logger);

        await createHandler.HandleAsync(new CreateStaffCommand("T1", "Sunita", "Sharma", "s@dps.edu.in", "111", "Teacher"));
        await createHandler.HandleAsync(new CreateStaffCommand("A1", "Vikram", "Deshmukh", "v@dps.edu.in", "222", "Admin"));

        var queryHandler = new GetStaffListQueryHandler(db, tenantContext);

        // Act
        var teacherResults = await queryHandler.HandleAsync(new GetStaffListQuery("Teacher", null));
        var allResults = await queryHandler.HandleAsync(new GetStaffListQuery(null, null));

        // Assert
        teacherResults.IsSuccess.Should().BeTrue();
        teacherResults.Value.Should().ContainSingle(s => s.EmployeeCode == "T1");

        allResults.IsSuccess.Should().BeTrue();
        allResults.Value.Should().HaveCount(2);
    }

    [Fact]
    public async Task UpdateStaff_ShouldModifyProfileAndRole()
    {
        var (db, _, tenantContext) = CreateInMemory();
        var createHandler = new CreateStaffCommandHandler(db, tenantContext, NullLogger<CreateStaffCommandHandler>.Instance);
        var created = await createHandler.HandleAsync(new CreateStaffCommand(
            "EMP-101", "Anita", "Verma", "anita@dps.edu.in", "9876543210", "Teacher", "TGT Science"));

        var updateHandler = new UpdateStaffCommandHandler(db, tenantContext, NullLogger<UpdateStaffCommandHandler>.Instance);
        var updated = await updateHandler.HandleAsync(new UpdateStaffCommand(
            created.Value.Id,
            "EMP-101A",
            "Anita",
            "Sharma",
            "anita.sharma@dps.edu.in",
            "9876543211",
            "Principal",
            "Principal"));

        updated.IsSuccess.Should().BeTrue();
        updated.Value.EmployeeCode.Should().Be("EMP-101A");
        updated.Value.FullName.Should().Be("Anita Sharma");
        updated.Value.Role.Should().Be("Principal");
        updated.Value.Mobile.Should().Be("9876543211");
    }
}
