using Microsoft.EntityFrameworkCore;
using School.Fees.Application.Common;
using School.Fees.Contracts.DTOs;
using School.Fees.Domain.Enums;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Fees.Application.Queries;

public record GetPendingUpiVerificationsQuery(
    string? Status = null,
    string? SearchTerm = null) : IQuery<List<PendingUpiVerificationDto>>;

public class GetPendingUpiVerificationsQueryHandler : IQueryHandler<GetPendingUpiVerificationsQuery, List<PendingUpiVerificationDto>>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetPendingUpiVerificationsQueryHandler(IFeesDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<PendingUpiVerificationDto>>> HandleAsync(
        GetPendingUpiVerificationsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<PendingUpiVerificationDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var targetStatus = PaymentStatus.PendingVerification;
        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<PaymentStatus>(query.Status, true, out var parsed) &&
            Enum.IsDefined(parsed))
        {
            targetStatus = parsed;
        }

        var joined = from p in _db.FeePayments.AsNoTracking()
                     join i in _db.FeeInvoices.AsNoTracking() on p.FeeInvoiceId equals i.Id
                     where p.TenantId == tenantId.Value
                           && i.TenantId == tenantId.Value
                           && p.Method == PaymentMethod.UpiIntent
                           && p.Status == targetStatus
                     select new { Payment = p, Invoice = i };

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            joined = joined.Where(x =>
                x.Invoice.StudentName.ToLower().Contains(term) ||
                x.Invoice.AdmissionNumber.ToLower().Contains(term) ||
                x.Invoice.InvoiceNumber.ToLower().Contains(term) ||
                x.Payment.MerchantTransactionRef.ToLower().Contains(term) ||
                (x.Payment.ProviderTransactionId != null && x.Payment.ProviderTransactionId.ToLower().Contains(term)));
        }

        var rows = await joined
            .OrderByDescending(x => x.Payment.SubmittedAt ?? x.Payment.UpdatedAt)
            .Take(200)
            .Select(x => new PendingUpiVerificationDto(
                x.Payment.Id,
                x.Invoice.Id,
                x.Invoice.StudentId,
                x.Invoice.StudentName,
                x.Invoice.AdmissionNumber,
                x.Invoice.ClassName,
                x.Invoice.InvoiceNumber,
                x.Invoice.TermName,
                x.Payment.Amount,
                x.Payment.MerchantTransactionRef,
                x.Payment.ProviderTransactionId ?? string.Empty,
                x.Payment.Status.ToString(),
                x.Payment.SubmittedAt,
                x.Payment.VerifiedAt,
                x.Payment.RejectionReason,
                x.Payment.Notes))
            .ToListAsync(cancellationToken);

        return Result<List<PendingUpiVerificationDto>>.Success(rows);
    }
}
