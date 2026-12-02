using Microsoft.EntityFrameworkCore;
using School.Payroll.Domain.Entities;

namespace School.Payroll.Application.Common;

public interface IPayrollDbContext
{
    DbSet<StaffSalaryStructure> SalaryStructures { get; }
    DbSet<PayrollRun> PayrollRuns { get; }
    DbSet<PayrollLineItem> PayrollLineItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
