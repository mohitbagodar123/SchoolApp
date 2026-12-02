using Microsoft.EntityFrameworkCore;
using School.Records.Application.Common;
using School.Records.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Queries.Staff;

public record GetStaffListQuery(string? Role = null, string? SearchTerm = null) : IQuery<List<StaffDetailDto>>;

public class GetStaffListQueryHandler : IQueryHandler<GetStaffListQuery, List<StaffDetailDto>>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetStaffListQueryHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<StaffDetailDto>>> HandleAsync(GetStaffListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<StaffDetailDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.Staff
            .AsNoTracking()
            .Include(s => s.TeachingAssignments)
            .Where(s => s.TenantId == tenantId.Value && s.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(query.Role) && query.Role != "All")
        {
            dbQuery = dbQuery.Where(s => s.Role == query.Role);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            dbQuery = dbQuery.Where(s =>
                s.FirstName.ToLower().Contains(term) ||
                s.LastName.ToLower().Contains(term) ||
                s.EmployeeCode.ToLower().Contains(term) ||
                s.Email.ToLower().Contains(term) ||
                s.Mobile.Contains(term));
        }

        var staffList = await dbQuery
            .OrderBy(s => s.FirstName)
            .ThenBy(s => s.LastName)
            .Select(s => new StaffDetailDto(
                s.Id,
                s.EmployeeCode,
                s.FirstName,
                s.LastName,
                s.FullName,
                s.Email,
                s.Mobile,
                s.Role,
                s.Designation,
                s.TeachingAssignments.Select(t => new TeachingAssignmentDto(
                    t.Id,
                    t.StaffId,
                    t.SectionId,
                    t.SubjectId,
                    t.IsClassTeacher)).ToList(),
                s.PhotoUrl))
            .ToListAsync(cancellationToken);

        return Result<List<StaffDetailDto>>.Success(staffList);
    }
}

public record GetStaffByIdQuery(Guid StaffId) : IQuery<StaffDetailDto>;

public class GetStaffByIdQueryHandler : IQueryHandler<GetStaffByIdQuery, StaffDetailDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetStaffByIdQueryHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<StaffDetailDto>> HandleAsync(GetStaffByIdQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StaffDetailDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var staff = await _db.Staff
            .AsNoTracking()
            .Include(s => s.TeachingAssignments)
            .FirstOrDefaultAsync(s => s.Id == query.StaffId && s.TenantId == tenantId.Value && s.DeletedAt == null, cancellationToken);

        if (staff == null)
        {
            return Result<StaffDetailDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff member not found."));
        }

        var dto = new StaffDetailDto(
            staff.Id,
            staff.EmployeeCode,
            staff.FirstName,
            staff.LastName,
            staff.FullName,
            staff.Email,
            staff.Mobile,
            staff.Role,
            staff.Designation,
            staff.TeachingAssignments.Select(t => new TeachingAssignmentDto(
                t.Id,
                t.StaffId,
                t.SectionId,
                t.SubjectId,
                t.IsClassTeacher)).ToList(),
            staff.PhotoUrl);

        return Result<StaffDetailDto>.Success(dto);
    }
}

public record GetTeachingAssignmentsQuery(Guid? SectionId = null, Guid? StaffId = null) : IQuery<List<TeachingAssignmentDto>>;

public class GetTeachingAssignmentsQueryHandler : IQueryHandler<GetTeachingAssignmentsQuery, List<TeachingAssignmentDto>>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetTeachingAssignmentsQueryHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<TeachingAssignmentDto>>> HandleAsync(GetTeachingAssignmentsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<TeachingAssignmentDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var dbQuery = _db.TeachingAssignments
            .AsNoTracking()
            .Where(t => t.TenantId == tenantId.Value);

        if (query.SectionId.HasValue && query.SectionId.Value != Guid.Empty)
        {
            dbQuery = dbQuery.Where(t => t.SectionId == query.SectionId.Value);
        }

        if (query.StaffId.HasValue && query.StaffId.Value != Guid.Empty)
        {
            dbQuery = dbQuery.Where(t => t.StaffId == query.StaffId.Value);
        }

        var assignments = await dbQuery
            .Select(t => new TeachingAssignmentDto(
                t.Id,
                t.StaffId,
                t.SectionId,
                t.SubjectId,
                t.IsClassTeacher))
            .ToListAsync(cancellationToken);

        return Result<List<TeachingAssignmentDto>>.Success(assignments);
    }
}
