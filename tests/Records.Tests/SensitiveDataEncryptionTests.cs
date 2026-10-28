using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Records.Application.Commands.Students;
using School.Records.Infrastructure.Persistence;
using School.Records.Infrastructure.Services;
using School.SharedKernel.MultiTenancy;
using Xunit;

namespace School.Records.Tests;

public class SensitiveDataEncryptionTests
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

    private static AesSensitiveDataEncryptor CreateEncryptor() =>
        new("test_super_secure_aes_256_key_for_records_module_testing");

    [Fact]
    public void AesEncryptor_RoundTrip_ShouldEncryptAndDecryptCorrectly()
    {
        // Arrange
        var encryptor = CreateEncryptor();
        var plainText = "Student has severe peanut allergy and requires Epipen.";

        // Act
        var cipher = encryptor.Encrypt(plainText);
        var decrypted = encryptor.Decrypt(cipher);

        // Assert
        cipher.Should().NotBe(plainText);
        decrypted.Should().Be(plainText);
    }

    [Fact]
    public async Task UpdateSensitiveInfo_With12DigitAadhaar_ShouldMaskAllExceptLast4Digits()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);
        var encryptor = CreateEncryptor();

        var studentHandler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);
        var student = await studentHandler.HandleAsync(new CreateStudentCommand(
            "ADM-999", "Rohan", "Verma", new DateOnly(2015, 1, 1), "Male",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, null, null, null, null));

        var sensitiveHandler = new UpdateStudentSensitiveInfoCommandHandler(db, tenantContext, encryptor, NullLogger<UpdateStudentSensitiveInfoCommandHandler>.Instance);

        // Act - STU-004: Update with full 12-digit Aadhaar "123456789012"
        var result = await sensitiveHandler.HandleAsync(new UpdateStudentSensitiveInfoCommand(
            student.Value.Id,
            MedicalNotes: "Asthma inhaler in backpack",
            DisabilityDetails: "Mild visual impairment",
            GovtIdNumber: "123456789012"));

        // Assert
        result.IsSuccess.Should().BeTrue();

        var inDb = await db.StudentSensitiveInfos.FirstOrDefaultAsync(s => s.StudentId == student.Value.Id);
        inDb.Should().NotBeNull();
        inDb!.GovtIdMasked.Should().Be("XXXX-XXXX-9012", "Full Aadhaar must NEVER be stored per STU-004!");
        inDb.MedicalNotesEncrypted.Should().NotBe("Asthma inhaler in backpack");
    }

    [Fact]
    public async Task GetSensitiveInfo_ShouldDecryptDataAndReturnMaskedGovtId()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);
        var encryptor = CreateEncryptor();

        var studentHandler = new CreateStudentCommandHandler(db, tenantContext, NullLogger<CreateStudentCommandHandler>.Instance);
        var student = await studentHandler.HandleAsync(new CreateStudentCommand(
            "ADM-888", "Simran", "Kaur", new DateOnly(2015, 1, 1), "Female",
            Guid.CreateVersion7(), Guid.CreateVersion7(), null, null, null, null, null));

        var updateHandler = new UpdateStudentSensitiveInfoCommandHandler(db, tenantContext, encryptor, NullLogger<UpdateStudentSensitiveInfoCommandHandler>.Instance);
        await updateHandler.HandleAsync(new UpdateStudentSensitiveInfoCommand(
            student.Value.Id,
            MedicalNotes: "Diabetic Type 1",
            DisabilityDetails: null,
            GovtIdNumber: "XXXX-XXXX-4444"));

        var queryHandler = new GetStudentSensitiveInfoQueryHandler(db, encryptor, NullLogger<GetStudentSensitiveInfoQueryHandler>.Instance);

        // Act - STU-005: Read sensitive info
        var result = await queryHandler.HandleAsync(new GetStudentSensitiveInfoQuery(student.Value.Id));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.MedicalNotes.Should().Be("Diabetic Type 1");
        result.Value.DisabilityDetails.Should().BeNull();
        result.Value.GovtIdMasked.Should().Be("XXXX-XXXX-4444");
    }
}
