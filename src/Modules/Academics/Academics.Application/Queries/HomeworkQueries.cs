using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Commands;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Queries;

public record GetHomeworkQuery(
    Guid? SectionId = null,
    Guid? SubjectId = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null) : IQuery<List<HomeworkAssignmentDto>>;

public class GetHomeworkQueryHandler : IQueryHandler<GetHomeworkQuery, List<HomeworkAssignmentDto>>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetHomeworkQueryHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<HomeworkAssignmentDto>>> HandleAsync(GetHomeworkQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<HomeworkAssignmentDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var q = _db.HomeworkAssignments
            .AsNoTracking()
            .Include(h => h.Completions)
            .Where(h => h.TenantId == tenantId.Value);

        if (query.SectionId.HasValue && query.SectionId.Value != Guid.Empty)
        {
            q = q.Where(h => h.SectionId == query.SectionId.Value);
        }

        if (query.SubjectId.HasValue && query.SubjectId.Value != Guid.Empty)
        {
            q = q.Where(h => h.SubjectId == query.SubjectId.Value);
        }

        if (query.FromDate.HasValue)
        {
            q = q.Where(h => h.DueDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            q = q.Where(h => h.AssignedDate <= query.ToDate.Value);
        }

        var items = await q
            .OrderByDescending(h => h.DueDate)
            .ThenByDescending(h => h.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return Result<List<HomeworkAssignmentDto>>.Success(
            items.Select(PublishHomeworkCommandHandler.ToDto).ToList());
    }
}
