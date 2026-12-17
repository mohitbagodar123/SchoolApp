using Microsoft.EntityFrameworkCore;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts;

namespace School.Tenancy.Infrastructure.Services;

public sealed class SchoolStructureDirectory : ISchoolStructureDirectory
{
    private readonly ITenancyDbContext _db;

    public SchoolStructureDirectory(ITenancyDbContext db)
    {
        _db = db;
    }

    public async Task<SchoolStructureLabelsDto?> GetLabelsAsync(
        Guid tenantId,
        Guid classRoomId,
        Guid sectionId,
        Guid academicYearId,
        CancellationToken cancellationToken = default)
    {
        var className = await _db.ClassRooms
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Id == classRoomId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var sectionName = await _db.Sections
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.Id == sectionId && s.ClassRoomId == classRoomId)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var academicYearName = await _db.AcademicYears
            .AsNoTracking()
            .Where(y => y.TenantId == tenantId && y.Id == academicYearId)
            .Select(y => y.Name)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (className is null || sectionName is null || academicYearName is null)
        {
            return null;
        }

        return new SchoolStructureLabelsDto(className, sectionName, academicYearName);
    }

    public async Task<Guid?> GetActiveAcademicYearIdAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var activeId = await _db.AcademicYears
            .AsNoTracking()
            .Where(y => y.TenantId == tenantId && y.IsCurrent)
            .Select(y => (Guid?)y.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (activeId.HasValue)
        {
            return activeId;
        }

        return await _db.AcademicYears
            .AsNoTracking()
            .Where(y => y.TenantId == tenantId)
            .OrderByDescending(y => y.StartDate)
            .Select(y => (Guid?)y.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
