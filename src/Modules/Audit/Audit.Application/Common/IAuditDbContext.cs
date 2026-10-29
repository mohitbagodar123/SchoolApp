using Microsoft.EntityFrameworkCore;
using School.Audit.Domain.Entities;

namespace School.Audit.Application.Common;

public interface IAuditDbContext
{
    DbSet<AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
