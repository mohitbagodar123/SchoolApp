using Microsoft.EntityFrameworkCore;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Infrastructure.Services;

public class SubjectDirectoryService : ISubjectDirectory
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;

    public SubjectDirectoryService(ITenancyDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<SubjectDto?> GetSubjectByIdAsync(Guid tenantId, Guid subjectId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Subject lookup");
        var subject = await _db.Subjects
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == subjectId, cancellationToken);

        return subject == null ? null : new SubjectDto(subject.Id, subject.Name, subject.Code, subject.IsElective);
    }

    public async Task<List<SubjectDto>> GetSubjectsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Subject roster lookup");
        return await _db.Subjects
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderBy(s => s.Name)
            .Select(s => new SubjectDto(s.Id, s.Name, s.Code, s.IsElective))
            .ToListAsync(cancellationToken);
    }
}
