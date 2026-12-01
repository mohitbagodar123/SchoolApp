using System.Security.Cryptography;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Fees.Application.Common;
using School.Fees.Contracts.DTOs;
using School.Fees.Domain.Entities;
using School.Fees.Domain.Enums;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Fees.Application.Commands;

public record CreateFeeStructureCommand(
    Guid AcademicYearId,
    Guid ClassRoomId,
    string ClassName,
    string TermName,
    DateOnly DueDate,
    string UpiVpa,
    List<FeeHeadItemDto> Items) : ICommand<FeeStructureDto>;

public class CreateFeeStructureCommandValidator : AbstractValidator<CreateFeeStructureCommand>
{
    public CreateFeeStructureCommandValidator()
    {
        RuleFor(x => x.TermName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ClassName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.UpiVpa).MaximumLength(100);
        RuleFor(x => x.Items).NotEmpty().WithMessage("At least one fee head item is required.");
    }
}

public class CreateFeeStructureCommandHandler : ICommandHandler<CreateFeeStructureCommand, FeeStructureDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CreateFeeStructureCommandHandler> _logger;

    public CreateFeeStructureCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ILogger<CreateFeeStructureCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<Result<FeeStructureDto>> HandleAsync(CreateFeeStructureCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<FeeStructureDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var parsedItems = new List<(string HeadName, FeeHeadCategory Category, decimal Amount, bool IsMandatory)>();
        foreach (var item in command.Items)
        {
            if (item.Amount <= 0)
            {
                return Result<FeeStructureDto>.Failure(Error.Validation("INVALID_AMOUNT", $"Fee head '{item.HeadName}' amount must be positive."));
            }

            if (!Enum.TryParse<FeeHeadCategory>(item.Category, true, out var cat))
            {
                cat = FeeHeadCategory.Other;
            }

            parsedItems.Add((item.HeadName, cat, item.Amount, item.IsMandatory));
        }

        var structure = FeeStructure.Create(
            tenantId.Value,
            command.AcademicYearId,
            command.ClassRoomId,
            command.ClassName,
            command.TermName,
            command.DueDate,
            command.UpiVpa,
            parsedItems,
            _currentUser.UserId);

        await _db.FeeStructures.AddAsync(structure, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created fee structure {StructureId} for term {TermName}", structure.Id, structure.TermName);
        return Result<FeeStructureDto>.Success(ToDto(structure));
    }

    internal static FeeStructureDto ToDto(FeeStructure s) => new(
        s.Id,
        s.AcademicYearId,
        s.ClassRoomId,
        s.ClassName,
        s.TermName,
        s.DueDate,
        s.UpiVpa,
        s.TotalAmount,
        s.IsActive,
        s.Items.Select(i => new FeeHeadItemDto(i.HeadName, i.Category.ToString(), i.Amount, i.IsMandatory)).ToList());
}

public record GenerateInvoicesForSectionCommand(
    Guid FeeStructureId,
    Guid SectionId,
    decimal DefaultConcessionAmount = 0m) : ICommand<List<FeeInvoiceDto>>;

public class GenerateInvoicesForSectionCommandHandler : ICommandHandler<GenerateInvoicesForSectionCommand, List<FeeInvoiceDto>>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ILogger<GenerateInvoicesForSectionCommandHandler> _logger;

    public GenerateInvoicesForSectionCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory,
        ILogger<GenerateInvoicesForSectionCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
        _logger = logger;
    }

    public async Task<Result<List<FeeInvoiceDto>>> HandleAsync(GenerateInvoicesForSectionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<FeeInvoiceDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var structure = await _db.FeeStructures
            .FirstOrDefaultAsync(s => s.Id == command.FeeStructureId && s.TenantId == tenantId.Value, cancellationToken);

        if (structure is null)
        {
            return Result<List<FeeInvoiceDto>>.Failure(Error.NotFound("FEE_STRUCTURE_NOT_FOUND", "Fee structure not found."));
        }

        var students = await _studentDirectory.GetStudentsBySectionAsync(tenantId.Value, command.SectionId, cancellationToken);
        if (students.Count == 0)
        {
            return Result<List<FeeInvoiceDto>>.Success([]);
        }

        var existingStudentIds = await _db.FeeInvoices
            .Where(i => i.TenantId == tenantId.Value && i.FeeStructureId == structure.Id)
            .Select(i => i.StudentId)
            .ToHashSetAsync(cancellationToken);

        var created = new List<FeeInvoice>();
        var items = structure.Items.Select(i => (i.HeadName, i.Category, i.Amount)).ToList();

        var structSuffix = structure.Id.ToString("N")[^6..].ToUpperInvariant();
        foreach (var student in students.Where(s => s.IsActive && !existingStudentIds.Contains(s.Id)))
        {
            var invNo = $"INV-{DateTime.UtcNow:yyyyMM}-{student.AdmissionNumber}-{structSuffix}";
            var invoice = FeeInvoice.Create(
                tenantId.Value,
                structure.Id,
                student.Id,
                student.FullName,
                student.AdmissionNumber,
                structure.ClassName,
                invNo,
                structure.TermName,
                structure.DueDate,
                structure.UpiVpa,
                items,
                command.DefaultConcessionAmount,
                lateFeeAmount: 0m,
                _currentUser.UserId);

            await _db.FeeInvoices.AddAsync(invoice, cancellationToken);
            created.Add(invoice);
        }

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Published {Count} fee invoices from structure {StructureId}", created.Count, structure.Id);

        return Result<List<FeeInvoiceDto>>.Success(created.Select(FeeMapping.ToInvoiceDto).ToList());
    }
}

public record CreateStudentInvoiceCommand(
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string ClassName,
    string TermName,
    DateOnly DueDate,
    string UpiVpa,
    List<FeeHeadItemDto> Items,
    decimal ConcessionAmount = 0m,
    decimal LateFeeAmount = 0m) : ICommand<FeeInvoiceDto>;

public class CreateStudentInvoiceCommandValidator : AbstractValidator<CreateStudentInvoiceCommand>
{
    public CreateStudentInvoiceCommandValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.StudentName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.TermName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.HeadName).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.Amount).GreaterThan(0);
        });
        RuleFor(x => x.ConcessionAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LateFeeAmount).GreaterThanOrEqualTo(0);
    }
}

public class CreateStudentInvoiceCommandHandler : ICommandHandler<CreateStudentInvoiceCommand, FeeInvoiceDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public CreateStudentInvoiceCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<FeeInvoiceDto>> HandleAsync(CreateStudentInvoiceCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<FeeInvoiceDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var items = command.Items.Select(i =>
        {
            if (!Enum.TryParse<FeeHeadCategory>(i.Category, true, out var cat))
            {
                cat = FeeHeadCategory.Other;
            }
            return (i.HeadName, cat, i.Amount);
        }).ToList();

        var suffix = RandomNumberGenerator.GetHexString(8);
        var invNo = $"INV-{DateTime.UtcNow:yyyyMM}-{suffix}";

        var invoice = FeeInvoice.Create(
            tenantId.Value,
            feeStructureId: null,
            command.StudentId,
            command.StudentName,
            string.IsNullOrWhiteSpace(command.AdmissionNumber) ? "ADM-NA" : command.AdmissionNumber,
            string.IsNullOrWhiteSpace(command.ClassName) ? "General" : command.ClassName,
            invNo,
            command.TermName,
            command.DueDate,
            command.UpiVpa,
            items,
            command.ConcessionAmount,
            command.LateFeeAmount,
            _currentUser.UserId);

        await _db.FeeInvoices.AddAsync(invoice, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<FeeInvoiceDto>.Success(FeeMapping.ToInvoiceDto(invoice));
    }
}

internal static class FeeMapping
{
    public static FeeInvoiceDto ToInvoiceDto(FeeInvoice i) => new(
        i.Id,
        i.FeeStructureId,
        i.StudentId,
        i.StudentName,
        i.AdmissionNumber,
        i.ClassName,
        i.InvoiceNumber,
        i.TermName,
        i.DueDate,
        i.UpiVpa,
        i.SubtotalAmount,
        i.ConcessionAmount,
        i.LateFeeAmount,
        i.NetAmount,
        i.PaidAmount,
        i.BalanceAmount,
        i.Status.ToString(),
        i.LineItems.Select(l => new FeeHeadItemDto(l.HeadName, l.Category.ToString(), l.Amount, true)).ToList(),
        i.Payments.OrderByDescending(p => p.CreatedAt).Select(ToPaymentDto).ToList());

    public static FeePaymentDto ToPaymentDto(FeePayment p) => new(
        p.Id,
        p.FeeInvoiceId,
        p.StudentId,
        p.Amount,
        p.Method.ToString(),
        p.Status.ToString(),
        p.MerchantTransactionRef,
        p.ProviderTransactionId,
        p.UpiIntentUri,
        p.ReceiptNumber,
        p.VerificationHash,
        p.PaidAt,
        p.Notes);
}
