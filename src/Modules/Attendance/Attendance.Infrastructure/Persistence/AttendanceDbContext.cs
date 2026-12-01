using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using School.Attendance.Application.Common;
using School.Attendance.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Attendance.Infrastructure.Persistence;

public class AttendanceDbContext : DbContext, IAttendanceDbContext
{
    private static long _inMemorySyncSeq = 1000;
    private readonly ITenantContext _tenantContext;

    public AttendanceDbContext(
        DbContextOptions<AttendanceDbContext> options,
        ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<AttendanceSession> Sessions => Set<AttendanceSession>();
    public DbSet<AttendanceEntry> Entries => Set<AttendanceEntry>();
    public DbSet<AttendanceAudit> Audits => Set<AttendanceAudit>();
    public DbSet<AttendanceEditRequest> EditRequests => Set<AttendanceEditRequest>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<ProcessedSyncOp> ProcessedSyncOps => Set<ProcessedSyncOp>();

    public async Task<long> NextSyncSeqAsync(CancellationToken cancellationToken = default)
    {
        if (Database.IsNpgsql())
        {
            await using var cmd = Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "SELECT nextval('attendance.sync_seq_generator')";
            if (Database.CurrentTransaction != null)
            {
                cmd.Transaction = Database.CurrentTransaction.GetDbTransaction();
            }
            if (cmd.Connection?.State != System.Data.ConnectionState.Open)
            {
                await Database.OpenConnectionAsync(cancellationToken);
            }
            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt64(result);
        }

        // In-memory or SQLite fallback
        return Interlocked.Increment(ref _inMemorySyncSeq);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("attendance");

        modelBuilder.Entity<AttendanceSession>(b =>
        {
            b.ToTable("attendance_sessions");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.SectionId, s.Date, s.Period }).IsUnique();
            b.Property(s => s.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(s => s.RowVersion).IsRowVersion();
            b.HasMany(s => s.Entries)
                .WithOne(e => e.Session)
                .HasForeignKey(e => e.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AttendanceEntry>(b =>
        {
            b.ToTable("attendance_entries");
            b.HasKey(e => e.Id);
            b.HasIndex(e => new { e.TenantId, e.SessionId });
            b.HasIndex(e => new { e.TenantId, e.StudentId });
            b.HasIndex(e => new { e.TenantId, e.SyncSeq });
            b.Property(e => e.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(e => e.Remarks).HasMaxLength(250);
            b.Property(e => e.RowVersion).IsRowVersion();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AttendanceAudit>(b =>
        {
            b.ToTable("attendance_audits");
            b.HasKey(a => a.Id);
            b.HasIndex(a => new { a.TenantId, a.EntryId });
            b.HasIndex(a => new { a.TenantId, a.SessionId });
            b.HasIndex(a => new { a.TenantId, a.CreatedAt });
            b.Property(a => a.OldStatus).HasMaxLength(20);
            b.Property(a => a.NewStatus).HasMaxLength(20).IsRequired();
            b.Property(a => a.ChangedByRole).HasMaxLength(50).IsRequired();
            b.Property(a => a.Reason).HasMaxLength(500).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<AttendanceEditRequest>(b =>
        {
            b.ToTable("attendance_edit_requests");
            b.HasKey(r => r.Id);
            b.HasIndex(r => new { r.TenantId, r.SessionId });
            b.HasIndex(r => new { r.TenantId, r.Status });
            b.Property(r => r.ProposedStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(r => r.Reason).HasMaxLength(500).IsRequired();
            b.Property(r => r.DecisionNotes).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<LeaveRequest>(b =>
        {
            b.ToTable("leave_requests");
            b.HasKey(l => l.Id);
            b.HasIndex(l => new { l.TenantId, l.StudentId, l.StartDate, l.EndDate });
            b.HasIndex(l => new { l.TenantId, l.SectionId, l.Status });
            b.Property(l => l.Category).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(l => l.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(l => l.Reason).HasMaxLength(500).IsRequired();
            b.Property(l => l.AttachmentUrl).HasMaxLength(500);
            b.Property(l => l.DecisionNotes).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<ProcessedSyncOp>(b =>
        {
            b.ToTable("processed_sync_ops");
            b.HasKey(p => p.Id);
            b.HasIndex(p => new { p.TenantId, p.OpId }).IsUnique();
            b.Property(p => p.EntityType).HasMaxLength(50).IsRequired();
            b.Property(p => p.Action).HasMaxLength(50).IsRequired();
            b.Property(p => p.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });
    }
}
