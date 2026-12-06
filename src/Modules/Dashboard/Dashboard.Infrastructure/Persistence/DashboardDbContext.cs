using Microsoft.EntityFrameworkCore;
using School.Dashboard.Application.Common;
using School.Dashboard.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Dashboard.Infrastructure.Persistence;

public class DashboardDbContext : DbContext, IDashboardDbContext
{
    private readonly ITenantContext _tenantContext;

    public DashboardDbContext(DbContextOptions<DashboardDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<TeacherAssignment> TeacherAssignments => Set<TeacherAssignment>();
    public DbSet<SubstituteGrant> SubstituteGrants => Set<SubstituteGrant>();
    public DbSet<SchoolExpense> SchoolExpenses => Set<SchoolExpense>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("dashboard");

        modelBuilder.Entity<TeacherAssignment>(b =>
        {
            b.ToTable("teacher_assignments");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.TenantId, x.SectionId });
            b.HasIndex(x => new { x.TenantId, x.TeacherUserId });
            b.HasIndex(x => new { x.TenantId, x.SectionId, x.IsClassTeacher });

            b.HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SubstituteGrant>(b =>
        {
            b.ToTable("substitute_grants");
            b.HasKey(x => x.Id);
            b.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.SectionId });
            b.HasIndex(x => new { x.TenantId, x.SubstituteTeacherUserId });
            b.HasIndex(x => new { x.TenantId, x.StartDate, x.EndDate });

            b.HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SchoolExpense>(b =>
        {
            b.ToTable("school_expenses");
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Category).HasMaxLength(50).IsRequired();
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.PaymentMode).HasMaxLength(40).IsRequired();
            b.Property(x => x.VendorName).HasMaxLength(160);
            b.Property(x => x.ReferenceNumber).HasMaxLength(100);
            b.Property(x => x.Notes).HasMaxLength(500);
            b.Property(x => x.VoidReason).HasMaxLength(300);

            b.HasIndex(x => new { x.TenantId, x.ExpenseDate });
            b.HasIndex(x => new { x.TenantId, x.Category });

            b.HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
