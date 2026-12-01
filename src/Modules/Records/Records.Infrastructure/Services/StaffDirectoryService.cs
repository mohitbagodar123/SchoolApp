using Microsoft.EntityFrameworkCore;
using School.Records.Application.Common;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.MultiTenancy;

namespace School.Records.Infrastructure.Services;

public class StaffDirectoryService : IStaffDirectory
{
    private readonly IRecordsDbContext _db;
    private readonly ISystemScope _systemScope;

    public StaffDirectoryService(IRecordsDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<List<StaffDto>> GetActiveStaffAsync(Guid tenantId, string? role = null, CancellationToken cancellationToken = default)
    {
        using (_systemScope.Begin($"StaffDirectoryService.GetActiveStaffAsync: tenant={tenantId}"))
        {
            var query = _db.Staff
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.DeletedAt == null);

            if (!string.IsNullOrWhiteSpace(role) && role != "All")
            {
                query = query.Where(s => s.Role == role);
            }

            return await query
                .OrderBy(s => s.FirstName)
                .ThenBy(s => s.LastName)
                .Select(s => new StaffDto(
                    s.Id,
                    s.EmployeeCode,
                    s.FirstName,
                    s.LastName,
                    s.FullName,
                    s.Email,
                    s.Mobile,
                    s.Role,
                    s.Designation))
                .ToListAsync(cancellationToken);
        }
    }
}
