using Microsoft.EntityFrameworkCore;
using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Contracts.DTOs;
using School.Messaging.Domain.Enums;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Messaging.Application.Queries;

public record GetMyConcernsQuery(string? Status = null) : IQuery<List<ConcernSummaryDto>>;

public class GetMyConcernsQueryHandler : IQueryHandler<GetMyConcernsQuery, List<ConcernSummaryDto>>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;

    public GetMyConcernsQueryHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
    }

    public async Task<Result<List<ConcernSummaryDto>>> HandleAsync(GetMyConcernsQuery query, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<List<ConcernSummaryDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var q = _db.Concerns
            .AsNoTracking()
            .Include(c => c.Messages)
            .Where(c => c.TenantId == tenantId && c.SubmittedByUserId == _currentUser.UserId);

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<ConcernStatus>(query.Status, true, out var statusFilter))
        {
            q = q.Where(c => c.Status == statusFilter);
        }

        var items = await q
            .OrderByDescending(c => c.UpdatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var result = new List<ConcernSummaryDto>(items.Count);
        foreach (var item in items)
        {
            string? studentName = null;
            if (item.StudentId.HasValue)
            {
                var student = await _studentDirectory.GetStudentByIdAsync(tenantId, item.StudentId.Value, cancellationToken);
                studentName = student?.FullName;
            }
            result.Add(ConcernMapper.ToSummaryDto(item, viewerIsParent: true, studentName, "Parent", now));
        }

        return Result<List<ConcernSummaryDto>>.Success(result);
    }
}

public record GetAssignedConcernsQuery(
    string? Status = null,
    string? Category = null,
    bool EscalatedOnly = false,
    bool CallbackRequestedOnly = false) : IQuery<List<ConcernSummaryDto>>;

public class GetAssignedConcernsQueryHandler : IQueryHandler<GetAssignedConcernsQuery, List<ConcernSummaryDto>>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;

    public GetAssignedConcernsQueryHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
    }

    public async Task<Result<List<ConcernSummaryDto>>> HandleAsync(GetAssignedConcernsQuery query, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<List<ConcernSummaryDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var role = _currentUser.Role ?? string.Empty;
        var q = _db.Concerns
            .AsNoTracking()
            .Include(c => c.Messages)
            .Where(c => c.TenantId == tenantId);

        if (string.Equals(role, "Teacher", StringComparison.OrdinalIgnoreCase))
        {
            q = q.Where(c => c.AssignedStaffUserId == _currentUser.UserId);
        }
        else if (string.Equals(role, "Accountant", StringComparison.OrdinalIgnoreCase))
        {
            q = q.Where(c => c.Category == ConcernCategory.Fees || c.RecipientType == ConcernRecipientType.SchoolOffice);
        }
        // Principal and SchoolAdmin see all school concerns

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<ConcernStatus>(query.Status, true, out var statusFilter))
        {
            q = q.Where(c => c.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(query.Category) && Enum.TryParse<ConcernCategory>(query.Category, true, out var categoryFilter))
        {
            q = q.Where(c => c.Category == categoryFilter);
        }

        if (query.EscalatedOnly)
        {
            q = q.Where(c => c.IsEscalated || c.RecipientType == ConcernRecipientType.Principal);
        }

        if (query.CallbackRequestedOnly)
        {
            q = q.Where(c => c.CallbackRequested);
        }

        var items = await q
            .OrderByDescending(c => c.Priority)
            .ThenByDescending(c => c.UpdatedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var result = new List<ConcernSummaryDto>(items.Count);
        foreach (var item in items)
        {
            string? studentName = null;
            if (!item.IsAnonymous && item.StudentId.HasValue)
            {
                var student = await _studentDirectory.GetStudentByIdAsync(tenantId, item.StudentId.Value, cancellationToken);
                studentName = student?.FullName;
            }
            result.Add(ConcernMapper.ToSummaryDto(item, viewerIsParent: false, studentName, null, now));
        }

        return Result<List<ConcernSummaryDto>>.Success(result);
    }
}

public record GetConcernDetailQuery(Guid ConcernId) : IQuery<ConcernDetailDto>;

public class GetConcernDetailQueryHandler : IQueryHandler<GetConcernDetailQuery, ConcernDetailDto>
{
    private readonly IMessagingDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;

    public GetConcernDetailQueryHandler(
        IMessagingDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
    }

    public async Task<Result<ConcernDetailDto>> HandleAsync(GetConcernDetailQuery query, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<ConcernDetailDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context is missing."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var concern = await _db.Concerns
            .AsNoTracking()
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == query.ConcernId && c.TenantId == tenantId, cancellationToken);

        if (concern is null)
        {
            return Result<ConcernDetailDto>.Failure(Error.NotFound("CONCERN_NOT_FOUND", "Concern not found."));
        }

        var role = _currentUser.Role ?? string.Empty;
        var isParent = string.Equals(role, "Parent", StringComparison.OrdinalIgnoreCase);

        if (isParent && concern.SubmittedByUserId != _currentUser.UserId)
        {
            return Result<ConcernDetailDto>.Failure(Error.Forbidden("FORBIDDEN", "Access denied."));
        }

        if (string.Equals(role, "Teacher", StringComparison.OrdinalIgnoreCase)
            && concern.AssignedStaffUserId != _currentUser.UserId)
        {
            return Result<ConcernDetailDto>.Failure(Error.Forbidden("FORBIDDEN", "This concern is not assigned to you."));
        }

        string? studentName = null;
        if ((!concern.IsAnonymous || isParent) && concern.StudentId.HasValue)
        {
            var student = await _studentDirectory.GetStudentByIdAsync(tenantId, concern.StudentId.Value, cancellationToken);
            studentName = student?.FullName;
        }

        return Result<ConcernDetailDto>.Success(
            ConcernMapper.ToDetailDto(concern, isParent, studentName, isParent ? "Parent" : null, DateTimeOffset.UtcNow));
    }
}
