using Microsoft.EntityFrameworkCore;
using School.Payroll.Application.Common;
using School.Payroll.Domain.Entities;
using School.SharedKernel.MultiTenancy;

namespace School.Payroll.Infrastructure.Persistence;

public class PayrollDbContext : DbContext, IPayrollDbContext
{
    private readonly ITenantContext _tenantContext;

    public PayrollDbContext(
        DbContextOptions<PayrollDbContext> options,
        ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<StaffSalaryStructure> SalaryStructures => Set<StaffSalaryStructure>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayrollLineItem> PayrollLineItems => Set<PayrollLineItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("payroll");

        modelBuilder.Entity<StaffSalaryStructure>(b =>
        {
            b.ToTable("staff_salary_structures");
            b.HasKey(s => s.Id);
            b.HasIndex(s => new { s.TenantId, s.StaffId, s.IsActive });
            b.Property(s => s.BasicSalary).HasPrecision(14, 2);
            b.Property(s => s.HraAmount).HasPrecision(14, 2);
            b.Property(s => s.OtherAllowances).HasPrecision(14, 2);
            b.Property(s => s.PfDeduction).HasPrecision(14, 2);
            b.Property(s => s.ProfessionalTax).HasPrecision(14, 2);
            b.Property(s => s.TdsDeduction).HasPrecision(14, 2);
            b.Property(s => s.OtherDeductions).HasPrecision(14, 2);
            b.Property(s => s.BankAccountLast4).HasMaxLength(8);
            b.Property(s => s.IfscCode).HasMaxLength(20);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PayrollRun>(b =>
        {
            b.ToTable("payroll_runs");
            b.HasKey(r => r.Id);
            b.HasIndex(r => new { r.TenantId, r.Year, r.Month }).IsUnique();
            b.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            b.Property(r => r.DayBasis).HasMaxLength(20).IsRequired();
            b.Property(r => r.TotalGrossPay).HasPrecision(16, 2);
            b.Property(r => r.TotalDeductions).HasPrecision(16, 2);
            b.Property(r => r.TotalNetPay).HasPrecision(16, 2);
            b.HasMany(r => r.LineItems)
                .WithOne(l => l.PayrollRun)
                .HasForeignKey(l => l.PayrollRunId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<PayrollLineItem>(b =>
        {
            b.ToTable("payroll_line_items");
            b.HasKey(l => l.Id);
            b.HasIndex(l => new { l.TenantId, l.PayrollRunId, l.StaffId }).IsUnique();
            b.Property(l => l.StaffName).HasMaxLength(150).IsRequired();
            b.Property(l => l.EmployeeCode).HasMaxLength(50).IsRequired();
            b.Property(l => l.Role).HasMaxLength(50).IsRequired();
            b.Property(l => l.PaidLeaveDays).HasPrecision(6, 2);
            b.Property(l => l.UnpaidLopDays).HasPrecision(6, 2);
            b.Property(l => l.PayableDays).HasPrecision(6, 2);
            b.Property(l => l.BasicSalary).HasPrecision(14, 2);
            b.Property(l => l.HraAmount).HasPrecision(14, 2);
            b.Property(l => l.OtherAllowances).HasPrecision(14, 2);
            b.Property(l => l.GrossSalary).HasPrecision(14, 2);
            b.Property(l => l.DailyRate).HasPrecision(14, 2);
            b.Property(l => l.LopDeduction).HasPrecision(14, 2);
            b.Property(l => l.FixedDeductions).HasPrecision(14, 2);
            b.Property(l => l.ManualAdjustment).HasPrecision(14, 2);
            b.Property(l => l.AdjustmentReason).HasMaxLength(300);
            b.Property(l => l.NetPayable).HasPrecision(14, 2);
            b.HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        });

        School.SharedKernel.Data.ModelBuilderExtensions.ApplyXminRowVersion(modelBuilder);
    }
}
