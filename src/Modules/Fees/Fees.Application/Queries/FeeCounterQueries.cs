using Microsoft.EntityFrameworkCore;
using School.Fees.Application.Commands;
using School.Fees.Application.Common;
using School.Fees.Contracts.DTOs;
using School.Fees.Domain.Enums;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Fees.Application.Queries;

public record GetStudentFeeCreditQuery(Guid StudentId) : IQuery<StudentFeeCreditSummaryDto>;

public class GetStudentFeeCreditQueryHandler : IQueryHandler<GetStudentFeeCreditQuery, StudentFeeCreditSummaryDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetStudentFeeCreditQueryHandler(IFeesDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<StudentFeeCreditSummaryDto>> HandleAsync(GetStudentFeeCreditQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StudentFeeCreditSummaryDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var entries = await _db.StudentFeeCreditEntries
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId.Value && c.StudentId == query.StudentId)
            .OrderByDescending(c => c.OccurredAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        var balance = await _db.StudentFeeCreditEntries
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId.Value && c.StudentId == query.StudentId)
            .SumAsync(c => c.Amount, cancellationToken);

        return Result<StudentFeeCreditSummaryDto>.Success(new StudentFeeCreditSummaryDto(
            query.StudentId,
            balance,
            entries.Select(CounterMapping.ToCreditDto).ToList()));
    }
}

public record GetActiveCashCounterSessionQuery : IQuery<CashCounterSessionDto?>;

public class GetActiveCashCounterSessionQueryHandler : IQueryHandler<GetActiveCashCounterSessionQuery, CashCounterSessionDto?>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public GetActiveCashCounterSessionQueryHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<CashCounterSessionDto?>> HandleAsync(GetActiveCashCounterSessionQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<CashCounterSessionDto?>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        var session = await _db.CashCounterSessions
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value
                && s.OpenedByUserId == userId
                && s.Status == CounterSessionStatus.Open)
            .OrderByDescending(s => s.OpenedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null)
        {
            return Result<CashCounterSessionDto?>.Success(null);
        }

        var live = await CounterMapping.ComputeExpectedTotalsAsync(
            _db, tenantId.Value, session.OpenedByUserId, session.OpenedAt, DateTimeOffset.UtcNow, cancellationToken);

        return Result<CashCounterSessionDto?>.Success(new CashCounterSessionDto(
            session.Id,
            session.OpenedByUserId,
            session.OpenedByName,
            session.OpenedAt,
            session.OpeningCashAmount,
            session.ClosedByUserId,
            session.ClosedAt,
            session.DeclaredCashAmount,
            live.Cash,
            live.Upi,
            live.Card,
            live.Cheque,
            live.NetBanking,
            session.VarianceAmount,
            session.Status.ToString(),
            session.Notes));
    }
}

public record GetCashCounterSessionsQuery(int Limit = 30) : IQuery<List<CashCounterSessionDto>>;

public class GetCashCounterSessionsQueryHandler : IQueryHandler<GetCashCounterSessionsQuery, List<CashCounterSessionDto>>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetCashCounterSessionsQueryHandler(IFeesDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<CashCounterSessionDto>>> HandleAsync(GetCashCounterSessionsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<CashCounterSessionDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var limit = Math.Clamp(query.Limit, 1, 100);
        var sessions = await _db.CashCounterSessions
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value)
            .OrderByDescending(s => s.OpenedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return Result<List<CashCounterSessionDto>>.Success(
            sessions.Select(CounterMapping.ToSessionDto).ToList());
    }
}
