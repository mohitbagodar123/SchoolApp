using Microsoft.EntityFrameworkCore;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Application.Queries.Academic;

public record GetAcademicYearsQuery : IQuery<List<AcademicYearDto>>;

public class GetAcademicYearsQueryHandler : IQueryHandler<GetAcademicYearsQuery, List<AcademicYearDto>>
{
    private readonly ITenancyDbContext _db;

    public GetAcademicYearsQueryHandler(ITenancyDbContext db)
    {
        _db = db;
    }

    public async Task<Result<List<AcademicYearDto>>> HandleAsync(GetAcademicYearsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var years = await _db.AcademicYears
            .AsNoTracking()
            .Include(y => y.Terms)
            .OrderByDescending(y => y.StartDate)
            .Select(y => new AcademicYearDto(
                y.Id,
                y.Name,
                y.StartDate,
                y.EndDate,
                y.IsCurrent,
                y.Terms.Select(t => new AcademicTermDto(t.Id, t.AcademicYearId, t.Name, t.StartDate, t.EndDate)).ToList()))
            .ToListAsync(cancellationToken);

        return Result<List<AcademicYearDto>>.Success(years);
    }
}

public record GetClassesWithSectionsQuery : IQuery<List<ClassRoomDto>>;

public class GetClassesWithSectionsQueryHandler : IQueryHandler<GetClassesWithSectionsQuery, List<ClassRoomDto>>
{
    private readonly ITenancyDbContext _db;

    public GetClassesWithSectionsQueryHandler(ITenancyDbContext db)
    {
        _db = db;
    }

    public async Task<Result<List<ClassRoomDto>>> HandleAsync(GetClassesWithSectionsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var classes = await _db.ClassRooms
            .AsNoTracking()
            .Include(c => c.Sections)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => new ClassRoomDto(
                c.Id,
                c.Name,
                c.DisplayOrder,
                c.Sections.Select(s => new SectionDto(s.Id, s.ClassRoomId, s.Name, s.RoomNumber, s.Capacity)).ToList()))
            .ToListAsync(cancellationToken);

        return Result<List<ClassRoomDto>>.Success(classes);
    }
}

public record GetSubjectsQuery : IQuery<List<SubjectDto>>;

public class GetSubjectsQueryHandler : IQueryHandler<GetSubjectsQuery, List<SubjectDto>>
{
    private readonly ITenancyDbContext _db;

    public GetSubjectsQueryHandler(ITenancyDbContext db)
    {
        _db = db;
    }

    public async Task<Result<List<SubjectDto>>> HandleAsync(GetSubjectsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var subjects = await _db.Subjects
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SubjectDto(s.Id, s.Name, s.Code, s.IsElective))
            .ToListAsync(cancellationToken);

        return Result<List<SubjectDto>>.Success(subjects);
    }
}

public record GetClassSubjectsQuery(Guid ClassRoomId) : IQuery<List<ClassSubjectDto>>;

public class GetClassSubjectsQueryHandler : IQueryHandler<GetClassSubjectsQuery, List<ClassSubjectDto>>
{
    private readonly ITenancyDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetClassSubjectsQueryHandler(ITenancyDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<ClassSubjectDto>>> HandleAsync(GetClassSubjectsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<ClassSubjectDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var items = await _db.ClassSubjects
            .AsNoTracking()
            .Where(cs => cs.TenantId == tenantId.Value && cs.ClassRoomId == query.ClassRoomId && cs.Subject != null)
            .OrderBy(cs => cs.DisplayOrder)
            .ThenBy(cs => cs.Subject!.Name)
            .Select(cs => new ClassSubjectDto(
                cs.Id,
                cs.ClassRoomId,
                cs.SubjectId,
                cs.Subject!.Name,
                cs.Subject.Code,
                cs.IsElective,
                cs.DisplayOrder))
            .ToListAsync(cancellationToken);

        return Result<List<ClassSubjectDto>>.Success(items);
    }
}
