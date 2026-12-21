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
    List<FeeHeadItemDto> Items,
    int LateFeeGraceDays = 0,
    decimal LateFeeFlatAmount = 0m,
    decimal LateFeePerDayAmount = 0m,
    decimal? LateFeeMaxAmount = null) : ICommand<FeeStructureDto>;

public class CreateFeeStructureCommandValidator : AbstractValidator<CreateFeeStructureCommand>
{
    public CreateFeeStructureCommandValidator()
    {
        RuleFor(x => x.TermName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ClassName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.UpiVpa).MaximumLength(100);
        RuleFor(x => x.Items).NotEmpty().WithMessage("At least one fee head item is required.");
        RuleFor(x => x.LateFeeGraceDays).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LateFeeFlatAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LateFeePerDayAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LateFeeMaxAmount).GreaterThanOrEqualTo(0).When(x => x.LateFeeMaxAmount.HasValue);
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

        var parsed = FeeStructureHelper.ParseItems(command.Items);
        if (parsed.IsFailure)
        {
            return Result<FeeStructureDto>.Failure(parsed.Error);
        }

        var structure = FeeStructure.Create(
            tenantId.Value,
            command.AcademicYearId,
            command.ClassRoomId,
            command.ClassName,
            command.TermName,
            command.DueDate,
            command.UpiVpa,
            parsed.Value,
            _currentUser.UserId,
            command.LateFeeGraceDays,
            command.LateFeeFlatAmount,
            command.LateFeePerDayAmount,
            command.LateFeeMaxAmount);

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
        s.Items.Select(i => new FeeHeadItemDto(i.HeadName, i.Category.ToString(), i.Amount, i.IsMandatory)).ToList(),
        s.LateFeeGraceDays,
        s.LateFeeFlatAmount,
        s.LateFeePerDayAmount,
        s.LateFeeMaxAmount);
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
            .Include(s => s.Items)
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

        var created = await FeeStructureHelper.PublishInvoicesForStudentsAsync(
            _db,
            tenantId.Value,
            structure,
            students,
            command.DefaultConcessionAmount,
            _currentUser.UserId,
            cancellationToken);

        _logger.LogInformation("Published {Count} fee invoices from structure {StructureId}", created.Count, structure.Id);

        return Result<List<FeeInvoiceDto>>.Success(created.Select(FeeMapping.ToInvoiceDto).ToList());
    }
}

public record UpdateFeeStructureCommand(
    Guid Id,
    string TermName,
    DateOnly DueDate,
    string UpiVpa,
    bool IsActive,
    List<FeeHeadItemDto> Items,
    int LateFeeGraceDays = 0,
    decimal LateFeeFlatAmount = 0m,
    decimal LateFeePerDayAmount = 0m,
    decimal? LateFeeMaxAmount = null) : ICommand<FeeStructureDto>;

public class UpdateFeeStructureCommandValidator : AbstractValidator<UpdateFeeStructureCommand>
{
    public UpdateFeeStructureCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TermName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.UpiVpa).MaximumLength(100);
        RuleFor(x => x.Items).NotEmpty().WithMessage("At least one fee head item is required.");
        RuleFor(x => x.LateFeeGraceDays).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LateFeeFlatAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LateFeePerDayAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LateFeeMaxAmount).GreaterThanOrEqualTo(0).When(x => x.LateFeeMaxAmount.HasValue);
    }
}

public class UpdateFeeStructureCommandHandler : ICommandHandler<UpdateFeeStructureCommand, FeeStructureDto>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<UpdateFeeStructureCommandHandler> _logger;

    public UpdateFeeStructureCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ILogger<UpdateFeeStructureCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<FeeStructureDto>> HandleAsync(UpdateFeeStructureCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<FeeStructureDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var structure = await _db.FeeStructures
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == command.Id && s.TenantId == tenantId.Value, cancellationToken);

        if (structure is null)
        {
            return Result<FeeStructureDto>.Failure(Error.NotFound("FEE_STRUCTURE_NOT_FOUND", "Fee structure not found."));
        }

        var parsed = FeeStructureHelper.ParseItems(command.Items);
        if (parsed.IsFailure)
        {
            return Result<FeeStructureDto>.Failure(parsed.Error);
        }

        structure.Update(
            command.TermName,
            command.DueDate,
            command.UpiVpa,
            command.IsActive,
            parsed.Value,
            command.LateFeeGraceDays,
            command.LateFeeFlatAmount,
            command.LateFeePerDayAmount,
            command.LateFeeMaxAmount);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated fee structure {StructureId}", structure.Id);
        return Result<FeeStructureDto>.Success(CreateFeeStructureCommandHandler.ToDto(structure));
    }
}

public record DeleteFeeStructureCommand(Guid Id) : ICommand<bool>;

public class DeleteFeeStructureCommandHandler : ICommandHandler<DeleteFeeStructureCommand, bool>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<DeleteFeeStructureCommandHandler> _logger;

    public DeleteFeeStructureCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ILogger<DeleteFeeStructureCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(DeleteFeeStructureCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var structure = await _db.FeeStructures
            .FirstOrDefaultAsync(s => s.Id == command.Id && s.TenantId == tenantId.Value, cancellationToken);

        if (structure is null)
        {
            return Result<bool>.Failure(Error.NotFound("FEE_STRUCTURE_NOT_FOUND", "Fee structure not found."));
        }

        var hasInvoices = await _db.FeeInvoices
            .AnyAsync(i => i.TenantId == tenantId.Value && i.FeeStructureId == structure.Id, cancellationToken);

        if (hasInvoices)
        {
            structure.Deactivate();
        }
        else
        {
            _db.FeeStructures.Remove(structure);
        }

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Deleted/deactivated fee structure {StructureId} (soft={Soft})", structure.Id, hasInvoices);
        return Result<bool>.Success(true);
    }
}

public record GenerateInvoicesForClassCommand(
    Guid FeeStructureId,
    decimal DefaultConcessionAmount = 0m) : ICommand<List<FeeInvoiceDto>>;

public class GenerateInvoicesForClassCommandHandler : ICommandHandler<GenerateInvoicesForClassCommand, List<FeeInvoiceDto>>
{
    private readonly IFeesDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ILogger<GenerateInvoicesForClassCommandHandler> _logger;

    public GenerateInvoicesForClassCommandHandler(
        IFeesDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory,
        ILogger<GenerateInvoicesForClassCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
        _logger = logger;
    }

    public async Task<Result<List<FeeInvoiceDto>>> HandleAsync(GenerateInvoicesForClassCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<FeeInvoiceDto>>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var structure = await _db.FeeStructures
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == command.FeeStructureId && s.TenantId == tenantId.Value, cancellationToken);

        if (structure is null)
        {
            return Result<List<FeeInvoiceDto>>.Failure(Error.NotFound("FEE_STRUCTURE_NOT_FOUND", "Fee structure not found."));
        }

        var students = await _studentDirectory.GetStudentsByClassAsync(tenantId.Value, structure.ClassRoomId, cancellationToken);
        if (students.Count == 0)
        {
            return Result<List<FeeInvoiceDto>>.Success([]);
        }

        var created = await FeeStructureHelper.PublishInvoicesForStudentsAsync(
            _db,
            tenantId.Value,
            structure,
            students,
            command.DefaultConcessionAmount,
            _currentUser.UserId,
            cancellationToken);

        _logger.LogInformation("Published {Count} class fee invoices from structure {StructureId}", created.Count, structure.Id);
        return Result<List<FeeInvoiceDto>>.Success(created.Select(FeeMapping.ToInvoiceDto).ToList());
    }
}

internal static class FeeStructureHelper
{
    public static Result<List<(string HeadName, FeeHeadCategory Category, decimal Amount, bool IsMandatory)>> ParseItems(
        IEnumerable<FeeHeadItemDto> items)
    {
        var parsedItems = new List<(string HeadName, FeeHeadCategory Category, decimal Amount, bool IsMandatory)>();
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.HeadName))
            {
                return Result<List<(string, FeeHeadCategory, decimal, bool)>>.Failure(
                    Error.Validation("INVALID_HEAD_NAME", "Fee head name is required."));
            }

            if (item.Amount <= 0)
            {
                return Result<List<(string, FeeHeadCategory, decimal, bool)>>.Failure(
                    Error.Validation("INVALID_AMOUNT", $"Fee head '{item.HeadName}' amount must be positive."));
            }

            if (!Enum.TryParse<FeeHeadCategory>(item.Category, true, out var cat))
            {
                cat = FeeHeadCategory.Other;
            }

            parsedItems.Add((item.HeadName.Trim(), cat, item.Amount, item.IsMandatory));
        }

        if (parsedItems.Count == 0)
        {
            return Result<List<(string, FeeHeadCategory, decimal, bool)>>.Failure(
                Error.Validation("ITEMS_REQUIRED", "At least one fee head item is required."));
        }

        return Result<List<(string, FeeHeadCategory, decimal, bool)>>.Success(parsedItems);
    }

    public static async Task<List<FeeInvoice>> PublishInvoicesForStudentsAsync(
        IFeesDbContext db,
        Guid tenantId,
        FeeStructure structure,
        IEnumerable<School.Records.Contracts.DTOs.StudentSummaryDto> students,
        decimal defaultConcessionAmount,
        Guid? createdBy,
        CancellationToken cancellationToken)
    {
        var existingStudentIds = await db.FeeInvoices
            .Where(i => i.TenantId == tenantId && i.FeeStructureId == structure.Id)
            .Select(i => i.StudentId)
            .ToHashSetAsync(cancellationToken);

        var created = new List<FeeInvoice>();
        var items = structure.Items.Select(i => (i.HeadName, i.Category, i.Amount)).ToList();
        var structSuffix = structure.Id.ToString("N")[^6..].ToUpperInvariant();

        foreach (var student in students.Where(s => s.IsActive && !existingStudentIds.Contains(s.Id)))
        {
            var invNo = $"INV-{DateTime.UtcNow:yyyyMM}-{student.AdmissionNumber}-{structSuffix}";
            var invoice = FeeInvoice.Create(
                tenantId,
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
                defaultConcessionAmount,
                lateFeeAmount: 0m,
                createdBy);

            await db.FeeInvoices.AddAsync(invoice, cancellationToken);
            created.Add(invoice);
        }

        await db.SaveChangesAsync(cancellationToken);
        return created;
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
        p.Notes,
        p.SubmittedAt,
        p.VerifiedAt,
        p.RejectionReason);
}
