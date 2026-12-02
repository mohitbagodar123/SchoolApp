using Microsoft.EntityFrameworkCore;
using School.Fees.Application.Common;
using School.Fees.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Fees.Infrastructure.Persistence;

public class FeesDbContext : DbContext, IFeesDbContext
{
    private readonly ITenantContext _tenantContext;

    public FeesDbContext(DbContextOptions<FeesDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<FeeStructure> FeeStructures => Set<FeeStructure>();
    public DbSet<FeeInvoice> FeeInvoices => Set<FeeInvoice>();
    public DbSet<FeePayment> FeePayments => Set<FeePayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("fees");

        modelBuilder.Entity<FeeStructure>(b =>
        {
            b.ToTable("fee_structures");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.AcademicYearId, s.ClassRoomId, s.TermName });
            b.Property(s => s.ClassName).HasMaxLength(80).IsRequired();
            b.Property(s => s.TermName).HasMaxLength(100).IsRequired();
            b.Property(s => s.UpiVpa).HasMaxLength(100).IsRequired();
            b.OwnsMany(s => s.Items, nb =>
            {
                nb.ToTable("fee_structure_items");
                nb.WithOwner().HasForeignKey("FeeStructureId");
                nb.Property<int>("Id").ValueGeneratedOnAdd();
                nb.HasKey("Id");
                nb.Property(p => p.HeadName).HasMaxLength(100).IsRequired();
                nb.Property(p => p.Category).HasConversion<string>().HasMaxLength(30).IsRequired();
                nb.Property(p => p.Amount).HasPrecision(10, 2);
            });
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<FeeInvoice>(b =>
        {
            b.ToTable("fee_invoices");
            b.HasKey(i => i.Id);
            b.HasIndex(i => new { i.TenantId, i.StudentId, i.DueDate });
            b.HasIndex(i => new { i.TenantId, i.InvoiceNumber }).IsUnique();
            b.Property(i => i.StudentName).HasMaxLength(150).IsRequired();
            b.Property(i => i.AdmissionNumber).HasMaxLength(50).IsRequired();
            b.Property(i => i.ClassName).HasMaxLength(80).IsRequired();
            b.Property(i => i.InvoiceNumber).HasMaxLength(64).IsRequired();
            b.Property(i => i.TermName).HasMaxLength(100).IsRequired();
            b.Property(i => i.UpiVpa).HasMaxLength(100).IsRequired();
            b.Property(i => i.SubtotalAmount).HasPrecision(10, 2);
            b.Property(i => i.ConcessionAmount).HasPrecision(10, 2);
            b.Property(i => i.LateFeeAmount).HasPrecision(10, 2);
            b.Property(i => i.NetAmount).HasPrecision(10, 2);
            b.Property(i => i.PaidAmount).HasPrecision(10, 2);
            b.Property(i => i.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(i => i.RowVersion).IsRowVersion();
            b.OwnsMany(i => i.LineItems, nb =>
            {
                nb.ToTable("fee_invoice_line_items");
                nb.WithOwner().HasForeignKey("FeeInvoiceId");
                nb.Property<int>("Id").ValueGeneratedOnAdd();
                nb.HasKey("Id");
                nb.Property(p => p.HeadName).HasMaxLength(100).IsRequired();
                nb.Property(p => p.Category).HasConversion<string>().HasMaxLength(30).IsRequired();
                nb.Property(p => p.Amount).HasPrecision(10, 2);
            });
            b.HasMany(i => i.Payments)
                .WithOne()
                .HasForeignKey(p => p.FeeInvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<FeePayment>(b =>
        {
            b.ToTable("fee_payments");
            b.HasKey(p => p.Id);
            b.HasIndex(p => new { p.TenantId, p.MerchantTransactionRef }).IsUnique();
            b.HasIndex(p => new { p.TenantId, p.ProviderTransactionId })
                .IsUnique()
                .HasFilter("\"ProviderTransactionId\" IS NOT NULL");
            b.HasIndex(p => new { p.TenantId, p.StudentId, p.Status });
            b.Property(p => p.Amount).HasPrecision(10, 2);
            b.Property(p => p.RowVersion).IsRowVersion();
            b.Property(p => p.Method).HasConversion<string>().HasMaxLength(30).IsRequired();
            b.Property(p => p.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(p => p.MerchantTransactionRef).HasMaxLength(64).IsRequired();
            b.Property(p => p.ProviderTransactionId).HasMaxLength(128);
            b.Property(p => p.UpiIntentUri).HasMaxLength(512);
            b.Property(p => p.ReceiptNumber).HasMaxLength(64);
            b.Property(p => p.VerificationHash).HasMaxLength(64);
            b.Property(p => p.Notes).HasMaxLength(500);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
