using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.Records.Application.Commands.Guardians;
using School.Records.Infrastructure.Persistence;
using School.SharedKernel.MultiTenancy;
using Xunit;

namespace School.Records.Tests;

public class ConsentTests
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
    public async Task RecordConsent_ShouldStoreConsentRecordWithEvidenceHash()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var recordHandler = new RecordConsentCommandHandler(db, tenantContext, NullLogger<RecordConsentCommandHandler>.Instance);
        var studentId = Guid.CreateVersion7();
        var guardianId = Guid.CreateVersion7();

        // Act - STU-009, DPDP-001: Record verifiable parental consent
        var result = await recordHandler.HandleAsync(new RecordConsentCommand(
            studentId,
            guardianId,
            Purpose: "ServiceDelivery",
            NoticeVersion: "v1.0",
            EvidenceText: "Guardian accepted privacy policy via OTP login on 2026-10-29"));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Purpose.Should().Be("ServiceDelivery");
        result.Value.NoticeVersion.Should().Be("v1.0");
        result.Value.IsGranted.Should().BeTrue();

        var inDb = await db.ConsentRecords.FirstOrDefaultAsync(c => c.Id == result.Value.Id);
        inDb.Should().NotBeNull();
        inDb!.EvidenceHash.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task WithdrawConsent_ShouldMarkWithdrawnAtAndIsGrantedFalse()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var recordHandler = new RecordConsentCommandHandler(db, tenantContext, NullLogger<RecordConsentCommandHandler>.Instance);
        var withdrawHandler = new WithdrawConsentCommandHandler(db, tenantContext, NullLogger<WithdrawConsentCommandHandler>.Instance);

        var consent = await recordHandler.HandleAsync(new RecordConsentCommand(
            Guid.CreateVersion7(), Guid.CreateVersion7(), "PhotoUse", "v1.0", "Accepted"));

        // Act - STU-010: Withdraw consent
        var withdrawResult = await withdrawHandler.HandleAsync(new WithdrawConsentCommand(consent.Value.Id));

        // Assert
        withdrawResult.IsSuccess.Should().BeTrue();

        var updated = await db.ConsentRecords.FindAsync(consent.Value.Id);
        updated.Should().NotBeNull();
        updated!.IsGranted.Should().BeFalse();
        updated.WithdrawnAt.Should().NotBeNull();
    }
}
