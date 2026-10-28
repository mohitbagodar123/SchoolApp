using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Commands.Settings;
using School.Tenancy.Application.Queries.Settings;
using School.Tenancy.Infrastructure.Persistence;
using Xunit;

namespace School.Tenancy.Tests;

public class SchoolSettingsTests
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
    public async Task GetSettings_WhenUnset_ShouldReturnDefaultDailyAttendanceAnd11AmCutOff()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var queryHandler = new GetSchoolSettingsQueryHandler(db, tenantContext);

        // Act
        var result = await queryHandler.HandleAsync(new GetSchoolSettingsQuery());

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AttendanceMode.Should().Be("Daily");
        result.Value.CutOffTime.Should().Be(new TimeSpan(11, 0, 0));
        result.Value.SmsFallbackEnabled.Should().BeTrue();
        result.Value.SupportedLanguages.Should().Contain("en").And.Contain("hi");
    }

    [Fact]
    public async Task UpdateSettings_ShouldPersistNewSettings()
    {
        // Arrange
        var (db, tenantId) = CreateDbContext();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var commandHandler = new UpdateSchoolSettingsCommandHandler(db, tenantContext, NullLogger<UpdateSchoolSettingsCommandHandler>.Instance);

        // Act
        var updateResult = await commandHandler.HandleAsync(new UpdateSchoolSettingsCommand(
            AttendanceMode: "PeriodWise",
            CutOffTime: new TimeSpan(10, 30, 0),
            GradingScheme: "GPA",
            SmsFallbackEnabled: false,
            SupportedLanguages: ["en", "hi", "mr"]));

        // Assert
        updateResult.IsSuccess.Should().BeTrue();
        updateResult.Value.AttendanceMode.Should().Be("PeriodWise");
        updateResult.Value.CutOffTime.Should().Be(new TimeSpan(10, 30, 0));
        updateResult.Value.GradingScheme.Should().Be("GPA");
        updateResult.Value.SmsFallbackEnabled.Should().BeFalse();
        updateResult.Value.SupportedLanguages.Should().HaveCount(3);

        // Verify in DB
        var saved = await db.SchoolSettings.FirstOrDefaultAsync(s => s.TenantId == tenantId);
        saved.Should().NotBeNull();
        saved!.AttendanceMode.Should().Be("PeriodWise");
        saved.CutOffTime.Should().Be(new TimeSpan(10, 30, 0));
    }
}
