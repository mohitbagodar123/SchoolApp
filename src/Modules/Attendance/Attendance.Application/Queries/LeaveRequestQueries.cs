using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Commands;
using School.Attendance.Application.Common;
using School.Attendance.Contracts.DTOs;
using School.Attendance.Domain.Enums;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Attendance.Application.Queries;

public record GetLeaveRequestsQuery(
    Guid? StudentId = null,
    Guid? SectionId = null,
    string? Status = null) : IQuery<List<LeaveRequestDto>>;

public class GetLeaveRequestsQueryHandler : IQueryHandler<GetLeaveRequestsQuery, List<LeaveRequestDto>>
{
    private readonly IAttendanceDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetLeaveRequestsQueryHandler(
        IAttendanceDbContext db,
        ITenantContext tenantContext,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
    }

    public async Task<Result<List<LeaveRequestDto>>> HandleAsync(GetLeaveRequestsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<LeaveRequestDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var q = _db.LeaveRequests.AsNoTracking().Where(l => l.TenantId == tenantId.Value);

        if (_currentUser is { IsAuthenticated: true } &&
            (string.Equals(_currentUser.Role, "Parent", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(_currentUser.Role, "Student", StringComparison.OrdinalIgnoreCase)))
        {
            var mobile = _currentUser.UserId.HasValue && _userDirectory is not null
                ? await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken)
                : null;
            var linkedIds = !string.IsNullOrWhiteSpace(mobile) && _guardianLinks is not null
                ? (await _guardianLinks.GetLinkedStudentsForGuardianMobileAsync(tenantId.Value, mobile, cancellationToken)).Select(s => s.StudentId).ToHashSet()
                : [];
            if (linkedIds.Count == 0)
            {
                return Result<List<LeaveRequestDto>>.Success([]);
            }
            q = q.Where(l => linkedIds.Contains(l.StudentId));
        }

        if (query.StudentId.HasValue && query.StudentId.Value != Guid.Empty)
        {
            q = q.Where(l => l.StudentId == query.StudentId.Value);
        }

        if (query.SectionId.HasValue && query.SectionId.Value != Guid.Empty)
        {
            q = q.Where(l => l.SectionId == query.SectionId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<LeaveStatus>(query.Status, true, out var statusFilter))
        {
            q = q.Where(l => l.Status == statusFilter);
        }

        var items = await q
            .OrderByDescending(l => l.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return Result<List<LeaveRequestDto>>.Success(
            items.Select(SubmitLeaveRequestCommandHandler.ToDto).ToList());
    }
}
