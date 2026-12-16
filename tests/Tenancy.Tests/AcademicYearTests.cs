using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Commands.Academic;
using School.Tenancy.Domain.Entities;
using School.Tenancy.Infrastructure.Persistence;
using Xunit;

namespace School.Tenancy.Tests;

public class AcademicYearTests
{
    private static (TenancyDbContext db, Guid tenantId) CreateDbContext()
    {
        var tenantId = Guid.CreateVersion7();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var options = new DbContextOptionsBuilder<TenancyDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var db = new TenancyDbContext(options, tenantContext);
        return (db, tenantId);
    }

    [Fact]
    public async Task CreateAcademicYear_WithSetCurrentTrue_ShouldAtomicallyDeactivatePriorCurrentYear()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var handler = new CreateAcademicYearCommandHandler(db, tenantContext, NullLogger<CreateAcademicYearCommandHandler>.Instance);

        // Add first year as current
        var firstResult = await handler.HandleAsync(new CreateAcademicYearCommand(
            "2025-2026",
            new DateOnly(2025, 4, 1),
            new DateOnly(2026, 3, 31),
            SetAsCurrent: true));

        firstResult.IsSuccess.Should().BeTrue();

        // Act - Add second year also as current
        var secondResult = await handler.HandleAsync(new CreateAcademicYearCommand(
            "2026-2027",
            new DateOnly(2026, 4, 1),
            new DateOnly(2027, 3, 31),
            SetAsCurrent: true));

        // Assert
        secondResult.IsSuccess.Should().BeTrue();

        var years = await db.AcademicYears.ToListAsync();
        years.Should().HaveCount(2);

        var firstYear = years.First(y => y.Name == "2025-2026");
        var secondYear = years.First(y => y.Name == "2026-2027");

        firstYear.IsCurrent.Should().BeFalse("Prior current year must be atomically marked non-current");
        secondYear.IsCurrent.Should().BeTrue("New year must be marked current");
    }

    [Fact]
    public async Task SetCurrentAcademicYear_ShouldSwitchCurrentYearAtomically()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var year1 = new AcademicYear
        {
            TenantId = tenantId,
            Name = "2024-2025",
            StartDate = new DateOnly(2024, 4, 1),
            EndDate = new DateOnly(2025, 3, 31),
            IsCurrent = false
        };

        var year2 = new AcademicYear
        {
            TenantId = tenantId,
            Name = "2025-2026",
            StartDate = new DateOnly(2025, 4, 1),
            EndDate = new DateOnly(2026, 3, 31),
            IsCurrent = true
        };

        db.AcademicYears.AddRange(year1, year2);
        await db.SaveChangesAsync();

        var handler = new SetCurrentAcademicYearCommandHandler(db, tenantContext, NullLogger<SetCurrentAcademicYearCommandHandler>.Instance);

        // Act - Switch to year1
        var result = await handler.HandleAsync(new SetCurrentAcademicYearCommand(year1.Id));

        // Assert
        result.IsSuccess.Should().BeTrue();

        var updatedYear1 = await db.AcademicYears.FindAsync(year1.Id);
        var updatedYear2 = await db.AcademicYears.FindAsync(year2.Id);

        updatedYear1!.IsCurrent.Should().BeTrue();
        updatedYear2!.IsCurrent.Should().BeFalse();
    }

    [Fact]
    public async Task SetClassSubjects_ShouldMapSubjectsAndPerClassElectiveFlag()
    {
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var classRoom = new ClassRoom { Id = Guid.CreateVersion7(), TenantId = tenantId, Name = "Class 10", DisplayOrder = 10 };
        var math = new Subject { Id = Guid.CreateVersion7(), TenantId = tenantId, Name = "Mathematics", Code = "041", IsElective = false };
        var cs = new Subject { Id = Guid.CreateVersion7(), TenantId = tenantId, Name = "Computer Science", Code = "083", IsElective = false };
        db.ClassRooms.Add(classRoom);
        db.Subjects.AddRange(math, cs);
        await db.SaveChangesAsync();

        var setHandler = new School.Tenancy.Application.Commands.Academic.SetClassSubjectsCommandHandler(
            db, tenantContext, NullLogger<School.Tenancy.Application.Commands.Academic.SetClassSubjectsCommandHandler>.Instance);

        var setResult = await setHandler.HandleAsync(new School.Tenancy.Application.Commands.Academic.SetClassSubjectsCommand(
            classRoom.Id,
            [
                new School.Tenancy.Application.Commands.Academic.ClassSubjectAssignmentItem(math.Id, IsElective: false, DisplayOrder: 1),
                new School.Tenancy.Application.Commands.Academic.ClassSubjectAssignmentItem(cs.Id, IsElective: true, DisplayOrder: 2)
            ]));

        setResult.IsSuccess.Should().BeTrue();
        setResult.Value.Should().HaveCount(2);
        setResult.Value.Single(x => x.SubjectId == cs.Id).IsElective.Should().BeTrue();
        setResult.Value.Single(x => x.SubjectId == math.Id).IsElective.Should().BeFalse();
    }
}
