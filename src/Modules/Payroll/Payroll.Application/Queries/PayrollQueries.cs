using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using School.Payroll.Application.Commands;
using School.Payroll.Application.Common;
using School.Payroll.Contracts.DTOs;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Payroll.Application.Queries;

public record GetSalaryStructuresQuery : IQuery<List<StaffSalaryStructureDto>>;

public class GetSalaryStructuresQueryHandler : IQueryHandler<GetSalaryStructuresQuery, List<StaffSalaryStructureDto>>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IStaffDirectory _staffDirectory;

    public GetSalaryStructuresQueryHandler(
        IPayrollDbContext db,
        ITenantContext tenantContext,
        IStaffDirectory staffDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _staffDirectory = staffDirectory;
    }

    public async Task<Result<List<StaffSalaryStructureDto>>> HandleAsync(
        GetSalaryStructuresQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<List<StaffSalaryStructureDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var staffMap = (await _staffDirectory.GetActiveStaffAsync(tenantId, null, cancellationToken))
            .ToDictionary(s => s.Id);

        var structures = await _db.SalaryStructures
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.IsActive)
            .ToListAsync(cancellationToken);

        return Result<List<StaffSalaryStructureDto>>.Success(structures.Select(s =>
        {
            staffMap.TryGetValue(s.StaffId, out var staff);
            return new StaffSalaryStructureDto(
                s.Id, s.StaffId, staff?.FullName ?? string.Empty, staff?.EmployeeCode ?? string.Empty, staff?.Role ?? string.Empty,
                s.EffectiveFrom, s.BasicSalary, s.HraAmount, s.OtherAllowances, s.GrossSalary,
                s.PfDeduction, s.ProfessionalTax, s.TdsDeduction, s.OtherDeductions,
                s.TotalFixedDeductions, s.BankAccountLast4, s.IfscCode);
        }).OrderBy(d => d.StaffName).ToList());
    }
}

public record GetPayrollRunsQuery : IQuery<List<PayrollRunSummaryDto>>;

public class GetPayrollRunsQueryHandler : IQueryHandler<GetPayrollRunsQuery, List<PayrollRunSummaryDto>>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetPayrollRunsQueryHandler(IPayrollDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<PayrollRunSummaryDto>>> HandleAsync(
        GetPayrollRunsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<List<PayrollRunSummaryDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var runs = await _db.PayrollRuns
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.Year)
            .ThenByDescending(r => r.Month)
            .Select(r => new PayrollRunSummaryDto(
                r.Id, r.Year, r.Month, r.Status.ToString(), r.DayBasis,
                r.TotalStaffCount, r.TotalGrossPay, r.TotalDeductions, r.TotalNetPay,
                r.FinalizedAt, r.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result<List<PayrollRunSummaryDto>>.Success(runs);
    }
}

public record GetPayrollRunDetailQuery(Guid PayrollRunId) : IQuery<PayrollRunDetailDto>;

public class GetPayrollRunDetailQueryHandler : IQueryHandler<GetPayrollRunDetailQuery, PayrollRunDetailDto>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetPayrollRunDetailQueryHandler(IPayrollDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<PayrollRunDetailDto>> HandleAsync(
        GetPayrollRunDetailQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<PayrollRunDetailDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var run = await _db.PayrollRuns
            .AsNoTracking()
            .Include(r => r.LineItems)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == query.PayrollRunId, cancellationToken);

        if (run is null)
        {
            return Result<PayrollRunDetailDto>.Failure(Error.NotFound("PAYROLL_NOT_FOUND", "Payroll run not found."));
        }

        return Result<PayrollRunDetailDto>.Success(GeneratePayrollRunCommandHandler.MapRunDetail(run, run.LineItems));
    }
}

public record ExportPayrollCsvQuery(Guid PayrollRunId) : IQuery<byte[]>;

public class ExportPayrollCsvQueryHandler : IQueryHandler<ExportPayrollCsvQuery, byte[]>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;

    public ExportPayrollCsvQueryHandler(IPayrollDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<byte[]>> HandleAsync(
        ExportPayrollCsvQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<byte[]>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var run = await _db.PayrollRuns
            .AsNoTracking()
            .Include(r => r.LineItems)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == query.PayrollRunId, cancellationToken);

        if (run is null)
        {
            return Result<byte[]>.Failure(Error.NotFound("PAYROLL_NOT_FOUND", "Payroll run not found."));
        }

        var sb = new StringBuilder();
        sb.AppendLine("EmployeeCode,StaffName,Role,WorkingDays,PresentDays,LateCount,HalfDays,PaidLeaveDays,UnpaidLopDays,AbsentDays,PayableDays,GrossSalary,LopDeduction,FixedDeductions,ManualAdjustment,NetPayable");

        foreach (var item in run.LineItems.OrderBy(i => i.StaffName))
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(item.EmployeeCode),
                EscapeCsv(item.StaffName),
                EscapeCsv(item.Role),
                item.WorkingDays.ToString(CultureInfo.InvariantCulture),
                item.PresentDays.ToString(CultureInfo.InvariantCulture),
                item.LateCount.ToString(CultureInfo.InvariantCulture),
                item.HalfDays.ToString(CultureInfo.InvariantCulture),
                item.PaidLeaveDays.ToString(CultureInfo.InvariantCulture),
                item.UnpaidLopDays.ToString(CultureInfo.InvariantCulture),
                item.AbsentDays.ToString(CultureInfo.InvariantCulture),
                item.PayableDays.ToString(CultureInfo.InvariantCulture),
                item.GrossSalary.ToString("F2", CultureInfo.InvariantCulture),
                item.LopDeduction.ToString("F2", CultureInfo.InvariantCulture),
                item.FixedDeductions.ToString("F2", CultureInfo.InvariantCulture),
                item.ManualAdjustment.ToString("F2", CultureInfo.InvariantCulture),
                item.NetPayable.ToString("F2", CultureInfo.InvariantCulture)));
        }

        return Result<byte[]>.Success(Encoding.UTF8.GetBytes(sb.ToString()));
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var trimmed = value.TrimStart();
        if (trimmed.StartsWith('=') || trimmed.StartsWith('+') || trimmed.StartsWith('-') || trimmed.StartsWith('@') || trimmed.StartsWith('\t') || trimmed.StartsWith('\r'))
        {
            value = "'" + value;
        }

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}

public record GeneratePayslipPdfQuery(Guid PayrollRunId, Guid StaffId, string Language = "en") : IQuery<byte[]>;

public class GeneratePayslipPdfQueryHandler : IQueryHandler<GeneratePayslipPdfQuery, byte[]>
{
    private readonly IPayrollDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantService _tenantService;
    private readonly IPayslipPdfGenerator _pdfGenerator;
    private readonly ISchoolSignatureService? _signatureService;

    public GeneratePayslipPdfQueryHandler(
        IPayrollDbContext db,
        ITenantContext tenantContext,
        ITenantService tenantService,
        IPayslipPdfGenerator pdfGenerator,
        ISchoolSignatureService? signatureService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _tenantService = tenantService;
        _pdfGenerator = pdfGenerator;
        _signatureService = signatureService;
    }

    public async Task<Result<byte[]>> HandleAsync(
        GeneratePayslipPdfQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<byte[]>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var run = await _db.PayrollRuns
            .AsNoTracking()
            .Include(r => r.LineItems)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == query.PayrollRunId, cancellationToken);

        if (run is null)
        {
            return Result<byte[]>.Failure(Error.NotFound("PAYROLL_NOT_FOUND", "Payroll run not found."));
        }

        var item = run.LineItems.FirstOrDefault(i => i.StaffId == query.StaffId);
        if (item is null)
        {
            return Result<byte[]>.Failure(Error.NotFound("LINE_ITEM_NOT_FOUND", "Staff payslip not found in this payroll run."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId, cancellationToken);
        var schoolName = school?.Name ?? "Vidyalaya School";

        var dto = new PayrollLineItemDto(
            item.Id, item.StaffId, item.StaffName, item.EmployeeCode, item.Role,
            item.CalendarDays, item.WorkingDays, item.PresentDays, item.LateCount,
            item.LateConvertedHalfDays, item.HalfDays, item.PaidLeaveDays, item.UnpaidLopDays,
            item.AbsentDays, item.OnDutyDays, item.PayableDays, item.BasicSalary,
            item.HraAmount, item.OtherAllowances, item.GrossSalary, item.DailyRate,
            item.LopDeduction, item.FixedDeductions, item.ManualAdjustment,
            item.AdjustmentReason, item.NetPayable);

        PdfSignatureAssets? pdfSigs = null;
        if (_signatureService is not null)
        {
            var schoolSigs = await _signatureService.GetSignatureBytesAsync(tenantId, cancellationToken);
            pdfSigs = new PdfSignatureAssets(
                PrincipalSignature: schoolSigs.PrincipalSignature,
                PrincipalName: schoolSigs.PrincipalName,
                SchoolSeal: schoolSigs.SchoolSeal,
                AuthorizedSignatory: schoolSigs.AuthorizedSignatory,
                AuthorizedSignatoryName: schoolSigs.AuthorizedSignatoryName);
        }

        var bytes = _pdfGenerator.GeneratePayslipPdf(dto, run.Year, run.Month, schoolName, query.Language, pdfSigs);
        return Result<byte[]>.Success(bytes);
    }
}
