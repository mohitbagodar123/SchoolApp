using Microsoft.EntityFrameworkCore;
using School.Fees.Domain.Entities;

namespace School.Fees.Application.Common;

public interface IFeesDbContext
{
    DbSet<FeeStructure> FeeStructures { get; }
    DbSet<FeeInvoice> FeeInvoices { get; }
    DbSet<FeePayment> FeePayments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
