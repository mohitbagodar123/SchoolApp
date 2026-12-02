using Microsoft.EntityFrameworkCore;
using School.Audit.Application.Common;
using School.Audit.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Audit.Infrastructure.Persistence;

public class AuditDbContext : DbContext, IAuditDbContext
{
    private readonly ITenantContext _tenantContext;

    public AuditDbContext(DbContextOptions<AuditDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("audit");

        modelBuilder.Entity<AuditLog>(b =>
        {
            b.ToTable("audit_logs");
            b.HasKey(a => a.Id);
            b.Property(a => a.Action).HasMaxLength(100).IsRequired();
            b.Property(a => a.EntityName).HasMaxLength(100).IsRequired();
            b.Property(a => a.EntityId).HasMaxLength(100).IsRequired();
            b.Property(a => a.ActorRole).HasMaxLength(50).IsRequired();
            b.Property(a => a.IpAddress).HasMaxLength(64);
            b.Property(a => a.UserAgent).HasMaxLength(256);
            b.Property(a => a.CorrelationId).HasMaxLength(128);

            b.HasIndex(a => new { a.TenantId, a.Timestamp });
            b.HasIndex(a => new { a.TenantId, a.ActorUserId });
            b.HasIndex(a => new { a.TenantId, a.EntityName, a.EntityId });

            b.HasQueryFilter(a => a.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
