using Microsoft.EntityFrameworkCore;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Application.Common;
using School.Tenancy.Contracts.DTOs;
using SchoolEntity = School.Tenancy.Domain.Entities.School;

namespace School.Tenancy.Application.Queries.Platform;

public record GetSchoolsListQuery(int Page = 1, int PageSize = 50) : IQuery<List<SchoolDto>>;

public class GetSchoolsListQueryHandler : IQueryHandler<GetSchoolsListQuery, List<SchoolDto>>
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;

    public GetSchoolsListQueryHandler(ITenancyDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<Result<List<SchoolDto>>> HandleAsync(GetSchoolsListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        using var scope = _systemScope.Begin("List schools for platform console");

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var schools = await _db.Schools
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new SchoolDto(
                s.Id,
                s.Name,
                s.Code,
                s.Board,
                s.TimeZone,
                s.Languages,
                s.Status,
                s.SuspensionReason,
                s.MaxStudents,
                s.SmsMonthlyCap,
                s.SmsUsedThisMonth,
                s.ContactEmail,
                s.ContactMobile,
                s.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<List<SchoolDto>>.Success(schools);
    }
}

public record GetSchoolByIdQuery(Guid SchoolId) : IQuery<SchoolDto>;

public class GetSchoolByIdQueryHandler : IQueryHandler<GetSchoolByIdQuery, SchoolDto>
{
    private readonly ITenancyDbContext _db;
    private readonly ISystemScope _systemScope;

    public GetSchoolByIdQueryHandler(ITenancyDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<Result<SchoolDto>> HandleAsync(GetSchoolByIdQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        using var scope = _systemScope.Begin("Get school details for platform console");

        var school = await _db.Schools
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == query.SchoolId, cancellationToken);

        if (school is null)
        {
            return Result<SchoolDto>.Failure(Error.NotFound("SCHOOL_NOT_FOUND", "School not found."));
        }

        return Result<SchoolDto>.Success(new SchoolDto(
            school.Id,
            school.Name,
            school.Code,
            school.Board,
            school.TimeZone,
            school.Languages,
            school.Status,
            school.SuspensionReason,
            school.MaxStudents,
            school.SmsMonthlyCap,
            school.SmsUsedThisMonth,
            school.ContactEmail,
            school.ContactMobile,
            school.CreatedAt));
    }
}
