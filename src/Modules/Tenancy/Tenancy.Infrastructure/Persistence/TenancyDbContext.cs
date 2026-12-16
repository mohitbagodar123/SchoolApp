using Microsoft.EntityFrameworkCore;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Common;
using School.Tenancy.Domain.Entities;
using SchoolEntity = School.Tenancy.Domain.Entities.School;

namespace School.Tenancy.Infrastructure.Persistence;

public class TenancyDbContext : DbContext, ITenancyDbContext
{
    private readonly ITenantContext _tenantContext;

    public TenancyDbContext(
        DbContextOptions<TenancyDbContext> options,
        ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<SchoolEntity> Schools => Set<SchoolEntity>();
    public DbSet<SchoolPayment> SchoolPayments => Set<SchoolPayment>();
    public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();
    public DbSet<AcademicTerm> AcademicTerms => Set<AcademicTerm>();
    public DbSet<ClassRoom> ClassRooms => Set<ClassRoom>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<ClassSubject> ClassSubjects => Set<ClassSubject>();
    public DbSet<SchoolSettings> SchoolSettings => Set<SchoolSettings>();
    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();
    public DbSet<ImportRowError> ImportRowErrors => Set<ImportRowError>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("tenancy");

        // Platform table (not tenant-scoped)
        modelBuilder.Entity<SchoolEntity>(b =>
        {
            b.ToTable("schools");
            b.HasKey(s => s.Id);
            b.HasIndex(s => s.Code).IsUnique();
            b.Property(s => s.Name).HasMaxLength(200).IsRequired();
            b.Property(s => s.Code).HasMaxLength(50).IsRequired();
            b.Property(s => s.Board).HasMaxLength(50).IsRequired();
            b.Property(s => s.TimeZone).HasMaxLength(100).IsRequired();
            b.Property(s => s.Status).HasMaxLength(20).IsRequired();
            b.Property(s => s.ContactEmail).HasMaxLength(255).IsRequired();
            b.Property(s => s.ContactMobile).HasMaxLength(20).IsRequired();
            b.Property(s => s.PaymentMode).HasMaxLength(30).IsRequired();
            b.Property(s => s.PaymentStatus).HasMaxLength(20).IsRequired();
            b.Property(s => s.SubscriptionPlan).HasMaxLength(50).IsRequired();
            b.Property(s => s.BillingCycle).HasMaxLength(20).IsRequired();
            b.Property(s => s.SubscriptionAmount).HasPrecision(12, 2);
            b.Property(s => s.PaymentReference).HasMaxLength(120);
            b.Property(s => s.BillingNotes).HasMaxLength(500);
            b.Property(s => s.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<SchoolPayment>(b =>
        {
            b.ToTable("school_payments");
            b.HasKey(p => p.Id);
            b.HasIndex(p => new { p.SchoolId, p.PaidOn });
            b.Property(p => p.Amount).HasPrecision(12, 2);
            b.Property(p => p.PaymentMode).HasMaxLength(30).IsRequired();
            b.Property(p => p.PaymentStatus).HasMaxLength(20).IsRequired();
            b.Property(p => p.PeriodLabel).HasMaxLength(80);
            b.Property(p => p.ReferenceNumber).HasMaxLength(120);
            b.Property(p => p.Notes).HasMaxLength(500);
            b.HasOne<SchoolEntity>()
                .WithMany()
                .HasForeignKey(p => p.SchoolId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Tenant-scoped tables with query filters
        modelBuilder.Entity<AcademicYear>(b =>
        {
            b.ToTable("academic_years");
            b.HasKey(y => y.Id);
            b.HasIndex(y => new { y.TenantId, y.Name }).IsUnique();
            b.Property(y => y.Name).HasMaxLength(100).IsRequired();
            b.HasMany(y => y.Terms)
                .WithOne(t => t.AcademicYear)
                .HasForeignKey(t => t.AcademicYearId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AcademicTerm>(b =>
        {
            b.ToTable("academic_terms");
            b.HasKey(t => t.Id);
            b.Property(t => t.Name).HasMaxLength(100).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ClassRoom>(b =>
        {
            b.ToTable("classes");
            b.HasKey(c => c.Id);
            b.HasIndex(c => new { c.TenantId, c.Name }).IsUnique();
            b.Property(c => c.Name).HasMaxLength(50).IsRequired();
            b.HasMany(c => c.Sections)
                .WithOne(s => s.ClassRoom)
                .HasForeignKey(s => s.ClassRoomId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<Section>(b =>
        {
            b.ToTable("sections");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.ClassRoomId, s.Name }).IsUnique();
            b.Property(s => s.Name).HasMaxLength(20).IsRequired();
            b.Property(s => s.RoomNumber).HasMaxLength(20);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<Subject>(b =>
        {
            b.ToTable("subjects");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.Code }).IsUnique();
            b.Property(s => s.Name).HasMaxLength(100).IsRequired();
            b.Property(s => s.Code).HasMaxLength(20).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ClassSubject>(b =>
        {
            b.ToTable("class_subjects");
            b.HasKey(cs => cs.Id);
            b.HasIndex(cs => new { cs.TenantId, cs.ClassRoomId, cs.SubjectId }).IsUnique();
            b.HasOne(cs => cs.ClassRoom)
                .WithMany()
                .HasForeignKey(cs => cs.ClassRoomId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(cs => cs.Subject)
                .WithMany()
                .HasForeignKey(cs => cs.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<SchoolSettings>(b =>
        {
            b.ToTable("school_settings");
            b.HasKey(s => s.Id);
            b.HasIndex(s => s.TenantId).IsUnique();
            b.Property(s => s.AttendanceMode).HasMaxLength(20).IsRequired();
            b.Property(s => s.GradingScheme).HasMaxLength(50).IsRequired();
            b.Property(s => s.PayrollDayBasis).HasMaxLength(20).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ImportJob>(b =>
        {
            b.ToTable("import_jobs");
            b.HasKey(j => j.Id);
            b.Property(j => j.Type).HasMaxLength(50).IsRequired();
            b.Property(j => j.Status).HasMaxLength(50).IsRequired();
            b.Property(j => j.FileName).HasMaxLength(255).IsRequired();
            b.HasMany(j => j.Errors)
                .WithOne(e => e.ImportJob)
                .HasForeignKey(e => e.ImportJobId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ImportRowError>(b =>
        {
            b.ToTable("import_row_errors");
            b.HasKey(e => e.Id);
            b.Property(e => e.ColumnName).HasMaxLength(100).IsRequired();
            b.Property(e => e.ErrorCode).HasMaxLength(50).IsRequired();
            b.Property(e => e.ErrorMessage).HasMaxLength(500).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
