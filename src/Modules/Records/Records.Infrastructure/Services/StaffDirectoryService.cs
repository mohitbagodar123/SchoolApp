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
                    s.Designation,
                    s.PhotoUrl))
                .ToListAsync(cancellationToken);
        }
    }

    public async Task<StaffDto?> GetByIdAsync(Guid tenantId, Guid staffId, CancellationToken cancellationToken = default)
    {
        using (_systemScope.Begin($"StaffDirectoryService.GetByIdAsync: tenant={tenantId}, staff={staffId}"))
        {
            return await _db.Staff
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Id == staffId && s.DeletedAt == null)
                .Select(s => new StaffDto(
                    s.Id,
                    s.EmployeeCode,
                    s.FirstName,
                    s.LastName,
                    s.FullName,
                    s.Email,
                    s.Mobile,
                    s.Role,
                    s.Designation,
                    s.PhotoUrl))
                .FirstOrDefaultAsync(cancellationToken);
        }
    }

    public async Task<StaffDto?> GetStaffByUserMatchAsync(Guid tenantId, string? email, string? mobile, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(mobile))
        {
            return null;
        }

        using (_systemScope.Begin($"StaffDirectoryService.GetStaffByUserMatchAsync: tenant={tenantId}"))
        {
            var normalizedEmail = email?.Trim().ToLowerInvariant();
            var normalizedMobile = mobile?.Trim();

            var staff = await _db.Staff
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.DeletedAt == null)
                .Where(s =>
                    (normalizedEmail != null && s.Email.ToLower() == normalizedEmail) ||
                    (normalizedMobile != null && s.Mobile == normalizedMobile))
                .OrderBy(s => s.CreatedAt)
                .Select(s => new StaffDto(
                    s.Id,
                    s.EmployeeCode,
                    s.FirstName,
                    s.LastName,
                    s.FullName,
                    s.Email,
                    s.Mobile,
                    s.Role,
                    s.Designation,
                    s.PhotoUrl))
                .FirstOrDefaultAsync(cancellationToken);

            return staff;
        }
    }

    public async Task<StaffDto?> GetClassTeacherForSectionAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default)
    {
        if (sectionId == Guid.Empty)
        {
            return null;
        }

        using (_systemScope.Begin($"StaffDirectoryService.GetClassTeacherForSectionAsync: tenant={tenantId}, section={sectionId}"))
        {
            var staffId = await _db.TeachingAssignments
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(t => t.TenantId == tenantId && t.SectionId == sectionId && t.IsClassTeacher)
                .Select(t => t.StaffId)
                .FirstOrDefaultAsync(cancellationToken);

            if (staffId == Guid.Empty)
            {
                return null;
            }

            return await GetByIdAsync(tenantId, staffId, cancellationToken);
        }
    }
}
