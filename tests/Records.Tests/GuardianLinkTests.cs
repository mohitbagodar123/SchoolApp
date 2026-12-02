using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Records.Application.Commands.Guardians;
using School.Records.Application.Commands.Students;
using School.Records.Application.Queries.Students;
using School.Records.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using Xunit;

namespace School.Records.Tests;

public class GuardianLinkTests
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
    public async Task LinkGuardian_ToMultipleStudents_ShouldAllowSameGuardianLinkedToSiblings()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var studentHandler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);
        var guardianHandler = new LinkGuardianCommandHandler(db, tenantContext, NullLogger<LinkGuardianCommandHandler>.Instance);

        var child1 = await studentHandler.HandleAsync(new CreateStudentCommand(
            "ADM-001", "Aarav", "Sharma", new DateOnly(2015, 1, 1), "Male",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, null, null, null, null));

        var child2 = await studentHandler.HandleAsync(new CreateStudentCommand(
            "ADM-002", "Diya", "Sharma", new DateOnly(2017, 3, 1), "Female",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, null, null, null, null));

        // Act - Link same guardian to both children (STU-002)
        var link1 = await guardianHandler.HandleAsync(new LinkGuardianCommand(
            child1.Value.Id, "+919876543210", "Rajesh", "Sharma", "Father", "rajesh@gmail.com", "Delhi"));

        var link2 = await guardianHandler.HandleAsync(new LinkGuardianCommand(
            child2.Value.Id, "+919876543210", "Rajesh", "Sharma", "Father", "rajesh@gmail.com", "Delhi"));

        // Assert
        link1.IsSuccess.Should().BeTrue();
        link2.IsSuccess.Should().BeTrue();

        var guardiansInDb = await db.Guardians.ToListAsync();
        guardiansInDb.Should().HaveCount(1, "Guardian account is matched by mobile number");

        var linksInDb = await db.GuardianStudentLinks.ToListAsync();
        linksInDb.Should().HaveCount(2, "Guardian is linked to both children");
    }

    [Fact]
    public async Task GetLinkedChildren_ForGuardianMobile_ShouldReturnBothChildren()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var studentHandler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);
        var guardianHandler = new LinkGuardianCommandHandler(db, tenantContext, NullLogger<LinkGuardianCommandHandler>.Instance);
        var queryHandler = new GetLinkedChildrenForParentQueryHandler(db);

        var child1 = await studentHandler.HandleAsync(new CreateStudentCommand(
            "ADM-101", "Kabir", "Mehta", new DateOnly(2014, 5, 1), "Male",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, "1", null, null, null));

        var child2 = await studentHandler.HandleAsync(new CreateStudentCommand(
            "ADM-102", "Ananya", "Mehta", new DateOnly(2016, 8, 1), "Female",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, "2", null, null, null));

        await guardianHandler.HandleAsync(new LinkGuardianCommand(
            child1.Value.Id, "9876543210", "Sunita", "Mehta", "Mother", null, null));
        await guardianHandler.HandleAsync(new LinkGuardianCommand(
            child2.Value.Id, "9876543210", "Sunita", "Mehta", "Mother", null, null));

        // Act - Query children by mobile per STU-003
        var result = await queryHandler.HandleAsync(new GetLinkedChildrenForParentQuery("9876543210"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Select(c => c.FullName).Should().Contain("Kabir Mehta").And.Contain("Ananya Mehta");
    }

    [Fact]
    public async Task GetLinkedChildren_WithMixedMobileFormats_ShouldReturnAllLinkedChildren()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var studentHandler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);
        var guardianHandler = new LinkGuardianCommandHandler(db, tenantContext, NullLogger<LinkGuardianCommandHandler>.Instance);
        var queryHandler = new GetLinkedChildrenForParentQueryHandler(db);

        var child1 = await studentHandler.HandleAsync(new CreateStudentCommand(
            "ADM-201", "Aarav", "Sharma", new DateOnly(2014, 5, 1), "Male",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, "1", null, null, null));

        var child2 = await studentHandler.HandleAsync(new CreateStudentCommand(
            "ADM-202", "Ananya", "Sharma", new DateOnly(2016, 8, 1), "Female",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, "2", null, null, null));

        await guardianHandler.HandleAsync(new LinkGuardianCommand(
            child1.Value.Id, "+918789484610", "Parent", "Sharma", "Father", null, null));
        await guardianHandler.HandleAsync(new LinkGuardianCommand(
            child2.Value.Id, "8789484610", "Parent", "Sharma", "Father", null, null));

        // Act
        var result = await queryHandler.HandleAsync(new GetLinkedChildrenForParentQuery("8789484610"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value.Select(c => c.FullName).Should().Contain("Aarav Sharma").And.Contain("Ananya Sharma");
        (await db.Guardians.CountAsync()).Should().Be(1);
    }
}
