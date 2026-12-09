using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Academics.Infrastructure.Persistence;

public class AcademicsDbContext : DbContext, IAcademicsDbContext
{
    private readonly ITenantContext _tenantContext;

    public AcademicsDbContext(
        DbContextOptions<AcademicsDbContext> options,
        ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<GradeScale> GradeScales => Set<GradeScale>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamSubject> ExamSubjects => Set<ExamSubject>();
    public DbSet<MarkSheet> MarkSheets => Set<MarkSheet>();
    public DbSet<MarkEntry> MarkEntries => Set<MarkEntry>();
    public DbSet<MarkEntryVersion> MarkEntryVersions => Set<MarkEntryVersion>();
    public DbSet<ReportCard> ReportCards => Set<ReportCard>();
    public DbSet<HomeworkAssignment> HomeworkAssignments => Set<HomeworkAssignment>();
    public DbSet<HomeworkCompletion> HomeworkCompletions => Set<HomeworkCompletion>();
    public DbSet<TimetableSlot> TimetableSlots => Set<TimetableSlot>();
    public DbSet<TimetableScheduleProfile> TimetableScheduleProfiles => Set<TimetableScheduleProfile>();
    public DbSet<TeacherSubstitution> TeacherSubstitutions => Set<TeacherSubstitution>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("academics");

        modelBuilder.Entity<GradeScale>(b =>
        {
            b.ToTable("grade_scales");
            b.HasKey(g => g.Id);
            b.HasIndex(g => new { g.TenantId, g.Name });
            b.Property(g => g.Name).HasMaxLength(100).IsRequired();
            b.Property(g => g.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.OwnsMany(g => g.Bands, nb =>
            {
                nb.ToTable("grade_bands");
                nb.WithOwner().HasForeignKey("GradeScaleId");
                nb.Property<int>("Id").ValueGeneratedOnAdd();
                nb.HasKey("Id");
                nb.Property(p => p.GradeLabel).HasMaxLength(20).IsRequired();
                nb.Property(p => p.Description).HasMaxLength(200);
            });
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<Exam>(b =>
        {
            b.ToTable("exams");
            b.HasKey(e => e.Id);
            b.HasIndex(e => new { e.TenantId, e.AcademicYearId, e.Code }).IsUnique();
            b.Property(e => e.Name).HasMaxLength(150).IsRequired();
            b.Property(e => e.Code).HasMaxLength(50).IsRequired();
            b.Property(e => e.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.HasMany(e => e.Subjects)
                .WithOne(s => s.Exam)
                .HasForeignKey(s => s.ExamId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ExamSubject>(b =>
        {
            b.ToTable("exam_subjects");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.ExamId, s.SubjectId, s.ClassRoomId }).IsUnique();
            b.Property(s => s.MaxMarks).HasPrecision(5, 2);
            b.Property(s => s.PassingMarks).HasPrecision(5, 2);
            b.Property(s => s.Weightage).HasPrecision(5, 2);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<MarkSheet>(b =>
        {
            b.ToTable("mark_sheets");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.ExamSubjectId, s.SectionId }).IsUnique();
            b.Property(s => s.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(s => s.ReopenReason).HasMaxLength(500);
            b.Property(s => s.RowVersion).IsRowVersion();
            b.HasMany(s => s.Entries)
                .WithOne(e => e.MarkSheet)
                .HasForeignKey(e => e.MarkSheetId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<MarkEntry>(b =>
        {
            b.ToTable("mark_entries");
            b.HasKey(e => e.Id);
            b.HasIndex(e => new { e.TenantId, e.MarkSheetId, e.StudentId }).IsUnique();
            b.Property(e => e.MarksObtained).HasPrecision(5, 2);
            b.Property(e => e.Remarks).HasMaxLength(250);
            b.HasMany(e => e.Versions)
                .WithOne()
                .HasForeignKey(v => v.MarkEntryId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<MarkEntryVersion>(b =>
        {
            b.ToTable("mark_entry_versions");
            b.HasKey(v => v.Id);
            b.HasIndex(v => new { v.TenantId, v.MarkEntryId, v.VersionNumber });
            b.Property(v => v.MarksObtained).HasPrecision(5, 2);
            b.Property(v => v.ChangedByRole).HasMaxLength(50).IsRequired();
            b.Property(v => v.Reason).HasMaxLength(500).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ReportCard>(b =>
        {
            b.ToTable("report_cards");
            b.HasKey(r => r.Id);
            b.HasIndex(r => new { r.TenantId, r.StudentId, r.ExamId });
            b.Property(r => r.TotalMarksObtained).HasPrecision(6, 2);
            b.Property(r => r.MaxPossibleMarks).HasPrecision(6, 2);
            b.Property(r => r.Percentage).HasPrecision(5, 2);
            b.Property(r => r.AttendancePercentage).HasPrecision(5, 2);
            b.Property(r => r.OverallGrade).HasMaxLength(20).IsRequired();
            b.Property(r => r.PdfBlobKey).HasMaxLength(500).IsRequired();
            b.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<HomeworkAssignment>(b =>
        {
            b.ToTable("homework_assignments");
            b.HasKey(h => h.Id);
            b.HasIndex(h => new { h.TenantId, h.SectionId, h.DueDate });
            b.Property(h => h.SubjectName).HasMaxLength(100).IsRequired();
            b.Property(h => h.Title).HasMaxLength(120).IsRequired();
            b.Property(h => h.Instructions).HasMaxLength(1000).IsRequired();
            b.Property(h => h.AttachmentUrl).HasMaxLength(500);
            b.HasMany(h => h.Completions)
                .WithOne()
                .HasForeignKey(c => c.HomeworkAssignmentId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<HomeworkCompletion>(b =>
        {
            b.ToTable("homework_completions");
            b.HasKey(c => c.Id);
            b.HasIndex(c => new { c.TenantId, c.HomeworkAssignmentId, c.StudentId }).IsUnique();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<TimetableSlot>(b =>
        {
            b.ToTable("timetable_slots");
            b.HasKey(t => t.Id);
            b.HasIndex(t => new { t.TenantId, t.SectionId, t.DayOfWeek, t.PeriodNumber }).IsUnique();
            b.HasIndex(t => new { t.TenantId, t.TeacherStaffId, t.DayOfWeek, t.PeriodNumber });
            b.Property(t => t.SubjectName).HasMaxLength(100).IsRequired();
            b.Property(t => t.SubjectCode).HasMaxLength(20);
            b.Property(t => t.TeacherName).HasMaxLength(150).IsRequired();
            b.Property(t => t.StartTime).HasMaxLength(10).IsRequired();
            b.Property(t => t.EndTime).HasMaxLength(10).IsRequired();
            b.Property(t => t.RoomNumber).HasMaxLength(50);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<TimetableScheduleProfile>(b =>
        {
            b.ToTable("timetable_schedule_profiles");
            b.HasKey(p => p.Id);
            b.HasIndex(p => new { p.TenantId, p.Name }).IsUnique();
            b.Property(p => p.Name).HasMaxLength(100).IsRequired();
            b.Property(p => p.SessionType).HasMaxLength(30).IsRequired();
            b.Property(p => p.WorkingDays).HasMaxLength(30).IsRequired();
            b.OwnsMany(p => p.Periods, pb =>
            {
                pb.ToTable("timetable_period_configs");
                pb.WithOwner().HasForeignKey("ScheduleProfileId");
                pb.Property(c => c.Id).ValueGeneratedNever();
                pb.HasKey(c => c.Id);
                pb.Property(c => c.Label).HasMaxLength(50).IsRequired();
                pb.Property(c => c.StartTime).HasMaxLength(10).IsRequired();
                pb.Property(c => c.EndTime).HasMaxLength(10).IsRequired();
                pb.Property(c => c.BreakAfterLabel).HasMaxLength(50);
                pb.Property(c => c.BreakAfterStartTime).HasMaxLength(10);
                pb.Property(c => c.BreakAfterEndTime).HasMaxLength(10);
            });
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<TeacherSubstitution>(b =>
        {
            b.ToTable("teacher_substitutions");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.Date, s.SubstituteTeacherStaffId, s.PeriodNumber });
            b.Property(s => s.SubjectName).HasMaxLength(100).IsRequired();
            b.Property(s => s.OriginalTeacherName).HasMaxLength(150).IsRequired();
            b.Property(s => s.SubstituteTeacherName).HasMaxLength(150).IsRequired();
            b.Property(s => s.Reason).HasMaxLength(250);
            b.Property(s => s.Status).HasMaxLength(20).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
