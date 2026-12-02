using Microsoft.EntityFrameworkCore;
using School.Fees.Application.Common;
using School.Fees.Contracts;
using School.Fees.Domain.Enums;
using School.SharedKernel.MultiTenancy;

namespace School.Fees.Infrastructure.Services;

public class FeeDuesService : IFeeDuesService
{
    private readonly IFeesDbContext _db;
    private readonly ISystemScope _systemScope;

    public FeeDuesService(IFeesDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<Dictionary<Guid, StudentFeeDuesDto>> GetPendingDuesByStudentIdsAsync(
        Guid tenantId,
        IEnumerable<Guid> studentIds,
        CancellationToken cancellationToken = default)
    {
        var idSet = studentIds.Distinct().ToList();
        if (idSet.Count == 0)
        {
            return [];
        }

        using var scope = _systemScope.Begin($"FeeDuesService.GetPendingDuesByStudentIdsAsync: tenant={tenantId}");

        var unpaid = await _db.FeeInvoices
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(i => i.TenantId == tenantId &&
                        idSet.Contains(i.StudentId) &&
                        i.Status != InvoiceStatus.Paid &&
                        i.Status != InvoiceStatus.Waived &&
                        i.NetAmount > i.PaidAmount)
            .Select(i => new { i.StudentId, Balance = i.NetAmount - i.PaidAmount })
            .ToListAsync(cancellationToken);

        return unpaid
            .GroupBy(x => x.StudentId)
            .ToDictionary(
                g => g.Key,
                g => new StudentFeeDuesDto(g.Key, g.Sum(x => x.Balance), g.Count()));
    }
}
