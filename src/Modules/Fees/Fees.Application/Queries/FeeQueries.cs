using Microsoft.EntityFrameworkCore;
using School.Fees.Application.Commands;
using School.Fees.Application.Common;
using School.Fees.Contracts.DTOs;
using School.Fees.Domain.Enums;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Fees.Application.Queries;

public record GetFeeStructuresQuery(Guid? ClassRoomId = null) : IQuery<List<FeeStructureDto>>;

public class GetFeeStructuresQueryHandler : IQueryHandler<GetFeeStructuresQuery, List<FeeStructureDto>>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetFeeStructuresQueryHandler(IFeesDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<FeeStructureDto>>> HandleAsync(GetFeeStructuresQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<FeeStructureDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var q = _db.FeeStructures.AsNoTracking().Where(s => s.TenantId == tenantId.Value);
        if (query.ClassRoomId.HasValue && query.ClassRoomId.Value != Guid.Empty)
        {
            q = q.Where(s => s.ClassRoomId == query.ClassRoomId.Value);
        }

        var items = await q.OrderByDescending(s => s.CreatedAt).Take(100).ToListAsync(cancellationToken);
        return Result<List<FeeStructureDto>>.Success(items.Select(CreateFeeStructureCommandHandler.ToDto).ToList());
    }
}

public record GetFeeInvoicesQuery(
    Guid? StudentId = null,
    string? Status = null,
    string? ClassName = null,
    string? TermName = null,
    string? SearchTerm = null) : IQuery<List<FeeInvoiceDto>>;

public class GetFeeInvoicesQueryHandler : IQueryHandler<GetFeeInvoicesQuery, List<FeeInvoiceDto>>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetFeeInvoicesQueryHandler(
        IFeesDbContext db,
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

    public async Task<Result<List<FeeInvoiceDto>>> HandleAsync(GetFeeInvoicesQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<FeeInvoiceDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var allowedStudentIds = await ParentFeeScopeHelper.ResolveAllowedStudentIdsAsync(
            tenantId.Value, _currentUser, _userDirectory, _guardianLinks, cancellationToken);

        var q = _db.FeeInvoices
            .AsNoTracking()
            .Include(i => i.Payments)
            .Where(i => i.TenantId == tenantId.Value);

        if (allowedStudentIds is not null)
        {
            if (query.StudentId.HasValue && query.StudentId.Value != Guid.Empty && !allowedStudentIds.Contains(query.StudentId.Value))
            {
                return Result<List<FeeInvoiceDto>>.Success([]);
            }
            q = q.Where(i => allowedStudentIds.Contains(i.StudentId));
        }

        if (query.StudentId.HasValue && query.StudentId.Value != Guid.Empty)
        {
            q = q.Where(i => i.StudentId == query.StudentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.ClassName))
        {
            var cls = query.ClassName.Trim();
            q = q.Where(i => i.ClassName == cls || i.ClassName.StartsWith(cls + "-") || i.ClassName.StartsWith(cls + " "));
        }

        if (!string.IsNullOrWhiteSpace(query.TermName))
        {
            q = q.Where(i => i.TermName == query.TermName.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim().ToLower();
            q = q.Where(i => i.StudentName.ToLower().Contains(search)
                          || i.AdmissionNumber.ToLower().Contains(search)
                          || i.InvoiceNumber.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<InvoiceStatus>(query.Status, true, out var status))
        {
            q = q.Where(i => i.Status == status);
        }

        var items = await q.OrderBy(i => i.ClassName).ThenBy(i => i.StudentName).ThenBy(i => i.DueDate).Take(500).ToListAsync(cancellationToken);
        return Result<List<FeeInvoiceDto>>.Success(items.Select(FeeMapping.ToInvoiceDto).ToList());
    }
}

public record GetClassFeeSummariesQuery(string? TermName = null) : IQuery<List<ClassFeeSummaryDto>>;

public class GetClassFeeSummariesQueryHandler : IQueryHandler<GetClassFeeSummariesQuery, List<ClassFeeSummaryDto>>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetClassFeeSummariesQueryHandler(IFeesDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<ClassFeeSummaryDto>>> HandleAsync(GetClassFeeSummariesQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<ClassFeeSummaryDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var q = _db.FeeInvoices
            .AsNoTracking()
            .Where(i => i.TenantId == tenantId.Value);

        if (!string.IsNullOrWhiteSpace(query.TermName))
        {
            q = q.Where(i => i.TermName == query.TermName.Trim());
        }

        var invoices = await q
            .Select(i => new { i.ClassName, i.NetAmount, i.PaidAmount, i.Status })
            .ToListAsync(cancellationToken);

        var groups = invoices
            .GroupBy(i => string.IsNullOrWhiteSpace(i.ClassName) ? "Unassigned" : i.ClassName.Trim())
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var total = g.Count();
                var paid = g.Count(x => x.Status == InvoiceStatus.Paid);
                var pending = total - paid;
                var billed = g.Sum(x => x.NetAmount);
                var collected = g.Sum(x => x.PaidAmount);
                var outstanding = Math.Max(0m, billed - collected);
                var pct = billed > 0 ? (double)(collected * 100m / billed) : 100.0;
                return new ClassFeeSummaryDto(g.Key, total, paid, pending, billed, collected, outstanding, Math.Round(pct, 1));
            })
            .ToList();

        return Result<List<ClassFeeSummaryDto>>.Success(groups);
    }
}

public record GetFeeSummaryQuery : IQuery<FeeSummaryDto>;

public class GetFeeSummaryQueryHandler : IQueryHandler<GetFeeSummaryQuery, FeeSummaryDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;

    public GetFeeSummaryQueryHandler(
        IFeesDbContext db,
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

    public async Task<Result<FeeSummaryDto>> HandleAsync(GetFeeSummaryQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<FeeSummaryDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var allowedStudentIds = await ParentFeeScopeHelper.ResolveAllowedStudentIdsAsync(
            tenantId.Value, _currentUser, _userDirectory, _guardianLinks, cancellationToken);

        var invoicesQuery = _db.FeeInvoices
            .AsNoTracking()
            .Where(i => i.TenantId == tenantId.Value);

        if (allowedStudentIds is not null)
        {
            invoicesQuery = invoicesQuery.Where(i => allowedStudentIds.Contains(i.StudentId));
        }

        var invoices = await invoicesQuery
            .Select(i => new { i.NetAmount, i.PaidAmount, i.Status })
            .ToListAsync(cancellationToken);

        var totalBilled = invoices.Sum(i => i.NetAmount);
        var totalCollected = invoices.Sum(i => i.PaidAmount);
        var paidCount = invoices.Count(i => i.Status == InvoiceStatus.Paid);

        return Result<FeeSummaryDto>.Success(new FeeSummaryDto(
            invoices.Count,
            paidCount,
            invoices.Count - paidCount,
            totalBilled,
            totalCollected,
            Math.Max(0m, totalBilled - totalCollected)));
    }
}

public record GetFeeReceiptDownloadQuery(Guid PaymentId, string Language = "en") : IQuery<(byte[] FileBytes, string FileName)>;

public class GetFeeReceiptDownloadQueryHandler : IQueryHandler<GetFeeReceiptDownloadQuery, (byte[] FileBytes, string FileName)>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantService _tenantService;
    private readonly IFeeReceiptPdfGenerator _pdfGenerator;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;
    private readonly IGuardianLinks? _guardianLinks;
    private readonly ISchoolSignatureService? _signatureService;

    public GetFeeReceiptDownloadQueryHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ITenantService tenantService,
        IFeeReceiptPdfGenerator pdfGenerator,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null,
        IGuardianLinks? guardianLinks = null,
        ISchoolSignatureService? signatureService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _tenantService = tenantService;
        _pdfGenerator = pdfGenerator;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
        _guardianLinks = guardianLinks;
        _signatureService = signatureService;
    }

    public async Task<Result<(byte[] FileBytes, string FileName)>> HandleAsync(GetFeeReceiptDownloadQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var payment = await _db.FeePayments
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == query.PaymentId && p.TenantId == tenantId.Value, cancellationToken);

        if (payment is null || payment.Status != PaymentStatus.Succeeded)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(Error.NotFound("RECEIPT_NOT_FOUND", "Paid fee receipt not found."));
        }

        var invoice = await _db.FeeInvoices
            .AsNoTracking()
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == payment.FeeInvoiceId && i.TenantId == tenantId.Value, cancellationToken);

        if (invoice is null)
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(Error.NotFound("INVOICE_NOT_FOUND", "Invoice not found."));
        }

        var allowedIds = await ParentFeeScopeHelper.ResolveAllowedStudentIdsAsync(
            tenantId.Value, _currentUser, _userDirectory, _guardianLinks, cancellationToken);
        if (allowedIds is not null && !allowedIds.Contains(invoice.StudentId))
        {
            return Result<(byte[] FileBytes, string FileName)>.Failure(Error.Forbidden("ACCESS_DENIED", "You do not have access to this fee receipt."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId.Value, cancellationToken);
        var schoolName = school?.Name ?? "Vidyalaya School";
        var schoolInfo = school is null
            ? null
            : new FeeReceiptSchoolInfo(
                school.Name,
                school.Code,
                school.Board,
                school.ContactEmail,
                school.ContactMobile);
        PdfSignatureAssets? pdfSigs = null;
        if (_signatureService is not null)
        {
            var schoolSigs = await _signatureService.GetSignatureBytesAsync(tenantId.Value, cancellationToken);
            pdfSigs = new PdfSignatureAssets(
                PrincipalSignature: schoolSigs.PrincipalSignature,
                PrincipalName: schoolSigs.PrincipalName,
                SchoolSeal: schoolSigs.SchoolSeal,
                AuthorizedSignatory: schoolSigs.AuthorizedSignatory,
                AuthorizedSignatoryName: schoolSigs.AuthorizedSignatoryName);
        }

        var bytes = _pdfGenerator.GenerateReceiptPdf(
            FeeMapping.ToInvoiceDto(invoice),
            FeeMapping.ToPaymentDto(payment),
            schoolName,
            query.Language,
            schoolInfo,
            pdfSigs);

        var fileName = $"{payment.ReceiptNumber ?? "fee-receipt"}.pdf";
        return Result<(byte[] FileBytes, string FileName)>.Success((bytes, fileName));
    }
}

internal static class ParentFeeScopeHelper
{
    public static async Task<HashSet<Guid>?> ResolveAllowedStudentIdsAsync(
        Guid tenantId,
        ICurrentUser? currentUser,
        IUserDirectory? userDirectory,
        IGuardianLinks? guardianLinks,
        CancellationToken cancellationToken)
    {
        if (currentUser is null || !currentUser.IsAuthenticated)
        {
            return null;
        }

        if (string.Equals(currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(currentUser.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!currentUser.UserId.HasValue || userDirectory is null || guardianLinks is null)
        {
            return [];
        }

        var mobile = await userDirectory.GetUserMobileAsync(currentUser.UserId.Value, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(mobile))
        {
            return [];
        }

        var linked = await guardianLinks.GetLinkedStudentsForGuardianMobileAsync(tenantId, mobile, cancellationToken).ConfigureAwait(false);
        return linked.Select(s => s.StudentId).ToHashSet();
    }
}
