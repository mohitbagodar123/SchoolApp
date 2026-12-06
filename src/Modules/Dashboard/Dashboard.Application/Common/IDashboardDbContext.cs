using Microsoft.EntityFrameworkCore;
using School.Dashboard.Domain.Entities;

namespace School.Dashboard.Application.Common;

public interface IDashboardDbContext
{
    DbSet<TeacherAssignment> TeacherAssignments { get; }
    DbSet<SubstituteGrant> SubstituteGrants { get; }
    DbSet<SchoolExpense> SchoolExpenses { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
