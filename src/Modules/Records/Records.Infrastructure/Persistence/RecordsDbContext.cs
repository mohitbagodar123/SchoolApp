using Microsoft.EntityFrameworkCore;
using School.Records.Application.Common;
using School.Records.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Records.Infrastructure.Persistence;

public class RecordsDbContext : DbContext, IRecordsDbContext
{
    private readonly ITenantContext _tenantContext;

    public RecordsDbContext(
        DbContextOptions<RecordsDbContext> options,
        ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<Guardian> Guardians => Set<Guardian>();
    public DbSet<GuardianStudentLink> GuardianStudentLinks => Set<GuardianStudentLink>();
    public DbSet<StudentEnrollment> StudentEnrollments => Set<StudentEnrollment>();
    public DbSet<StudentElective> StudentElectives => Set<StudentElective>();
    public DbSet<StudentSensitiveInfo> StudentSensitiveInfos => Set<StudentSensitiveInfo>();
    public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<TeachingAssignment> TeachingAssignments => Set<TeachingAssignment>();
    public DbSet<PromotionBatch> PromotionBatches => Set<PromotionBatch>();
    public DbSet<PromotionDecision> PromotionDecisions => Set<PromotionDecision>();
    public DbSet<CertificateIssuance> CertificateIssuances => Set<CertificateIssuance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("records");

        modelBuilder.Entity<Student>(b =>
        {
            b.ToTable("students");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.AdmissionNumber }).IsUnique();
            b.HasIndex(s => new { s.TenantId, s.CurrentClassRoomId, s.CurrentSectionId });
            b.Property(s => s.AdmissionNumber).HasMaxLength(50).IsRequired();
            b.Property(s => s.FirstName).HasMaxLength(100).IsRequired();
            b.Property(s => s.LastName).HasMaxLength(100).IsRequired();
            b.Property(s => s.Gender).HasMaxLength(10).IsRequired();
            b.Property(s => s.RollNumber).HasMaxLength(20);
            b.Property(s => s.PhotoUrl).HasMaxLength(500);
            b.Property(s => s.Address).HasMaxLength(500);
            b.Property(s => s.PreviousSchool).HasMaxLength(200);
            b.Property(s => s.RowVersion).IsRowVersion();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<Guardian>(b =>
        {
            b.ToTable("guardians");
            b.HasKey(g => g.Id);
            b.HasIndex(g => new { g.TenantId, g.Mobile });
            b.Property(g => g.Mobile).HasMaxLength(20).IsRequired();
            b.Property(g => g.FirstName).HasMaxLength(100).IsRequired();
            b.Property(g => g.LastName).HasMaxLength(100).IsRequired();
            b.Property(g => g.Email).HasMaxLength(255);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<GuardianStudentLink>(b =>
        {
            b.ToTable("guardian_student_links");
            b.HasKey(l => l.Id);
            b.HasIndex(l => new { l.TenantId, l.GuardianId, l.StudentId }).IsUnique();
            b.Property(l => l.Relationship).HasMaxLength(50).IsRequired();
            b.HasOne(l => l.Guardian)
                .WithMany(g => g.StudentLinks)
                .HasForeignKey(l => l.GuardianId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(l => l.Student)
                .WithMany(s => s.GuardianLinks)
                .HasForeignKey(l => l.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<StudentEnrollment>(b =>
        {
            b.ToTable("student_enrollments");
            b.HasKey(e => e.Id);
            b.HasIndex(e => new { e.TenantId, e.StudentId, e.AcademicYearId });
            b.Property(e => e.RollNumber).HasMaxLength(20);
            b.Property(e => e.Status).HasMaxLength(20).IsRequired();
            b.HasOne(e => e.Student)
                .WithMany(s => s.Enrollments)
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<StudentSensitiveInfo>(b =>
        {
            b.ToTable("student_sensitive_info");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.StudentId }).IsUnique();
            b.Property(s => s.GovtIdMasked).HasMaxLength(50);
            b.HasOne(s => s.Student)
                .WithOne(st => st.SensitiveInfo)
                .HasForeignKey<StudentSensitiveInfo>(s => s.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ConsentRecord>(b =>
        {
            b.ToTable("consent_records");
            b.HasKey(c => c.Id);
            b.HasIndex(c => new { c.TenantId, c.StudentId, c.Purpose });
            b.Property(c => c.Purpose).HasMaxLength(50).IsRequired();
            b.Property(c => c.NoticeVersion).HasMaxLength(20).IsRequired();
            b.Property(c => c.EvidenceHash).HasMaxLength(128);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<Staff>(b =>
        {
            b.ToTable("staff");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.EmployeeCode }).IsUnique();
            b.Property(s => s.EmployeeCode).HasMaxLength(50).IsRequired();
            b.Property(s => s.FirstName).HasMaxLength(100).IsRequired();
            b.Property(s => s.LastName).HasMaxLength(100).IsRequired();
            b.Property(s => s.Email).HasMaxLength(255).IsRequired();
            b.Property(s => s.Mobile).HasMaxLength(20).IsRequired();
            b.Property(s => s.Role).HasMaxLength(50).IsRequired();
            b.Property(s => s.Designation).HasMaxLength(100);
            b.Property(s => s.PhotoUrl).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<TeachingAssignment>(b =>
        {
            b.ToTable("teaching_assignments");
            b.HasKey(t => t.Id);
            b.HasIndex(t => new { t.TenantId, t.StaffId, t.SectionId, t.SubjectId });
            b.HasOne(t => t.Staff)
                .WithMany(s => s.TeachingAssignments)
                .HasForeignKey(t => t.StaffId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PromotionBatch>(b =>
        {
            b.ToTable("promotion_batches");
            b.HasKey(p => p.Id);
            b.HasIndex(p => new { p.TenantId, p.SourceAcademicYearId, p.TargetAcademicYearId, p.SourceSectionId }).IsUnique();
            b.Property(p => p.RollNumberStrategy).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(p => p.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.HasMany(p => p.Decisions)
                .WithOne(d => d.Batch)
                .HasForeignKey(d => d.BatchId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PromotionDecision>(b =>
        {
            b.ToTable("promotion_decisions");
            b.HasKey(d => d.Id);
            b.HasIndex(d => new { d.TenantId, d.BatchId, d.StudentId }).IsUnique();
            b.Property(d => d.StudentName).HasMaxLength(200).IsRequired();
            b.Property(d => d.AdmissionNumber).HasMaxLength(50).IsRequired();
            b.Property(d => d.AnnualPercentage).HasPrecision(5, 2);
            b.Property(d => d.AttendancePercentage).HasPrecision(5, 2);
            b.Property(d => d.PendingFeeDues).HasPrecision(14, 2);
            b.Property(d => d.Outcome).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(d => d.NewRollNumber).HasMaxLength(20);
            b.Property(d => d.Remarks).HasMaxLength(300);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<CertificateIssuance>(b =>
        {
            b.ToTable("certificate_issuances");
            b.HasKey(x => x.Id);
            b.Property(x => x.StudentName).HasMaxLength(200).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.OperationId }).IsUnique();
            b.Property(x => x.AdmissionNumber).HasMaxLength(50).IsRequired();
            b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(x => x.CertificateNumber).HasMaxLength(32).IsRequired();
            b.Property(x => x.ClassName).HasMaxLength(120).IsRequired();
            b.Property(x => x.Details).HasMaxLength(300).IsRequired();
            b.Property(x => x.AcademicYear).HasMaxLength(20);
            b.Property(x => x.Language).HasMaxLength(2).IsRequired();
            b.Property(x => x.PdfBytes).HasColumnType("bytea").IsRequired();
            b.HasIndex(x => new { x.TenantId, x.CertificateNumber }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.StudentId, x.IssuedAt });
            b.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            b.HasQueryFilter(x => x.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<StudentElective>(b =>
        {
            b.ToTable("student_electives");
            b.HasKey(e => e.Id);
            b.HasIndex(e => new { e.TenantId, e.StudentId, e.SubjectId, e.AcademicYearId }).IsUnique();
            b.HasOne(e => e.Student)
                .WithMany()
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
