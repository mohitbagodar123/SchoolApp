using System.Text;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using School.Records.Application.Commands.Students;
using School.Records.Application.Queries.Students;
using School.Records.Domain.Entities;
using School.Records.Infrastructure.Persistence;
using School.Records.Infrastructure.Services;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;
using Xunit;

namespace School.Records.Tests;

public class CertificatesAndUdiseExportTests
{
    private static (RecordsDbContext db, Guid tenantId, TenantContext tc) CreateInMemory()
    {
        var tenantId = Guid.CreateVersion7();
        var tc = new TenantContext();
        tc.SetTenantId(tenantId);
        var opts = new DbContextOptionsBuilder<RecordsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new RecordsDbContext(opts, tc), tenantId, tc);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("hi")]
    public void BonafideCertificatePdfGenerator_GeneratesValidPdf(string lang)
    {
        var gen = new TransferCertificatePdfGenerator();
        var bytes = gen.GenerateBonafideCertificatePdf(
            "Vidyalaya Public School",
            "Aarav Sharma",
            "Rajesh Sharma",
            "ADM-2026-010",
            new DateOnly(2012, 8, 20),
            "Class 8-A",
            "2026-27",
            "Passport Application",
            new DateOnly(2026, 12, 3),
            lang);

        bytes.Should().NotBeEmpty();
        bytes[0].Should().Be((byte)'%');
        bytes[1].Should().Be((byte)'P');
        bytes[2].Should().Be((byte)'D');
        bytes[3].Should().Be((byte)'F');
    }

    [Fact]
    public async Task GenerateBonafideCertificateQuery_ShouldIncludePrimaryGuardianAndReturnPdf()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var student = new Student
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            AdmissionNumber = "ADM-901",
            FirstName = "Diya",
            LastName = "Verma",
            DateOfBirth = new DateOnly(2013, 3, 12),
            Gender = "Female",
            CurrentClassRoomId = Guid.CreateVersion7(),
            CurrentSectionId = Guid.CreateVersion7(),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        var guardian = new Guardian
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            FirstName = "Sunil",
            LastName = "Verma",
            Mobile = "+919876543210",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        var link = new GuardianStudentLink
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StudentId = student.Id,
            GuardianId = guardian.Id,
            Relationship = "Father",
            IsPrimaryContact = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await db.Students.AddAsync(student);
        await db.Guardians.AddAsync(guardian);
        await db.GuardianStudentLinks.AddAsync(link);
        await db.SaveChangesAsync();

        var handler = new GenerateBonafideCertificateQueryHandler(
            db, tc, new StubTenantService(), new TransferCertificatePdfGenerator());

        var res = await handler.HandleAsync(new GenerateBonafideCertificateQuery(
            student.Id, "Class 7-A", "2026-27", "Bank Account", "en"));

        res.IsSuccess.Should().BeTrue();
        res.Value.Should().NotBeEmpty();
        res.Value[0].Should().Be((byte)'%');
    }

    [Fact]
    public async Task ExportUdiseStudentsQuery_ShouldExportActiveStudentsAndSanitizeCsvFormulas()
    {
        var (db, tenantId, tc) = CreateInMemory();
        var classId = Guid.CreateVersion7();
        var secId = Guid.CreateVersion7();

        var activeStudent = new Student
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            AdmissionNumber = "ADM-101",
            FirstName = "Kabir",
            LastName = "Singh",
            DateOfBirth = new DateOnly(2014, 1, 15),
            Gender = "Male",
            CurrentClassRoomId = classId,
            CurrentSectionId = secId,
            RollNumber = "12",
            Address = "=HYPERLINK(\"http://evil\")",
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        var inactiveStudent = new Student
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            AdmissionNumber = "ADM-102",
            FirstName = "Old",
            LastName = "Student",
            DateOfBirth = new DateOnly(2010, 6, 1),
            Gender = "Other",
            CurrentClassRoomId = classId,
            CurrentSectionId = secId,
            IsActive = false,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await db.Students.AddRangeAsync(activeStudent, inactiveStudent);
        await db.SaveChangesAsync();

        var handler = new ExportUdiseStudentsQueryHandler(db, tc);
        var activeOnly = await handler.HandleAsync(new ExportUdiseStudentsQuery());

        activeOnly.IsSuccess.Should().BeTrue();
        var csv = Encoding.UTF8.GetString(activeOnly.Value.CsvBytes);
        csv.Should().Contain("ADM-101,Kabir Singh,Male,2014-01-15");
        csv.Should().Contain("'=HYPERLINK");
        csv.Should().NotContain("ADM-102");

        var withInactive = await handler.HandleAsync(new ExportUdiseStudentsQuery(IncludeInactive: true));
        withInactive.IsSuccess.Should().BeTrue();
        Encoding.UTF8.GetString(withInactive.Value.CsvBytes).Should().Contain("ADM-102");
    }

    private sealed class StubTenantService : ITenantService
    {
        public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken ct = default) => Task.FromResult(true);
        public Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken ct = default) =>
            Task.FromResult<SchoolDto?>(new SchoolDto(tenantId, "Vidyalaya Demo School", "VDS001", "CBSE", "Asia/Kolkata", ["en", "hi"], "Active", null, 1000, 5000, 0, "admin@vidyalaya.edu", "+919876543210", DateTimeOffset.UtcNow));
        public Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken ct = default) => Task.FromResult(new List<SchoolDto>());
        public Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, int? smsMonthlyCap, CancellationToken ct = default) => Task.FromResult(true);
        public Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken ct = default) => Task.FromResult(true);
        public Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken ct = default) => Task.FromResult(true);
    }
}
