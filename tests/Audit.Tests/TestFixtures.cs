using Microsoft.EntityFrameworkCore;
using School.Audit.Application.Common;
using School.Audit.Infrastructure.Persistence;
using School.Identity.Contracts;
using School.SharedKernel.MultiTenancy;

namespace School.Audit.Tests;

public class TestTenantContext : ITenantContext
{
    public Guid? TenantId { get; set; }
    public string? SchoolCode { get; set; }
    public string? TimeZone { get; set; } = "Asia/Kolkata";
}

public class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; } = Guid.NewGuid();
    public string? Email { get; set; } = "admin@vidyalaya.local";
    public string? Role { get; set; } = "SchoolAdmin";
    public Guid? MembershipId { get; set; } = Guid.NewGuid();
    public Guid? DeviceId { get; set; } = Guid.NewGuid();
    public int? PermissionVersion { get; set; } = 1;
    public bool IsAuthenticated => true;
    public Guid? TenantId { get; set; }
}

public static class TestFixtures
{
    public static AuditDbContext CreateAuditDbContext(Guid tenantId, string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
            .Options;

        var tenantContext = new TestTenantContext { TenantId = tenantId };
        return new AuditDbContext(options, tenantContext);
    }
}
