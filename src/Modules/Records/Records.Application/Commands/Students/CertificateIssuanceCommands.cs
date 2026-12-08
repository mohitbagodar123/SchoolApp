using FluentValidation;
using Microsoft.EntityFrameworkCore;
using School.Identity.Contracts;
using School.Records.Application.Common;
using School.Records.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.CQRS.Idempotency;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Commands.Students;

public record IssueCertificateCommand(
    Guid StudentId,
    string Type,
    string ClassName,
    string Details,
    string? AcademicYear = null,
    string Language = "en",
    Guid OpId = default) : IIdempotentCommand<IssuedCertificateDto>;

public record IssuedCertificateDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    string Type,
    string CertificateNumber,
    string ClassName,
    string Details,
    string? AcademicYear,
    string Language,
    DateTimeOffset IssuedAt,
    Guid IssuedByUserId);

public record IssuedCertificateDocumentDto(
    Guid Id,
    string CertificateNumber,
    string Type,
    byte[] PdfBytes);

public class IssueCertificateCommandValidator : AbstractValidator<IssueCertificateCommand>
{
    public IssueCertificateCommandValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.OpId).NotEmpty();
        RuleFor(x => x.Type).Must(type => Enum.TryParse<CertificateType>(type, true, out _))
            .WithMessage("Certificate type must be Bonafide or Transfer.");
        RuleFor(x => x.ClassName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Details).NotEmpty().MaximumLength(300);
        RuleFor(x => x.AcademicYear).NotEmpty().MaximumLength(20)
            .When(x => string.Equals(x.Type, nameof(CertificateType.Bonafide), StringComparison.OrdinalIgnoreCase));
        RuleFor(x => x.AcademicYear).MaximumLength(20);
        RuleFor(x => x.Language).Must(language =>
            string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(language, "hi", StringComparison.OrdinalIgnoreCase));
    }
}

public class IssueCertificateCommandHandler : ICommandHandler<IssueCertificateCommand, IssuedCertificateDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IQueryHandler<GenerateTransferCertificateQuery, byte[]> _transferGenerator;
    private readonly IQueryHandler<GenerateBonafideCertificateQuery, byte[]> _bonafideGenerator;

    public IssueCertificateCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IQueryHandler<GenerateTransferCertificateQuery, byte[]> transferGenerator,
        IQueryHandler<GenerateBonafideCertificateQuery, byte[]> bonafideGenerator)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _transferGenerator = transferGenerator;
        _bonafideGenerator = bonafideGenerator;
    }

    public async Task<Result<IssuedCertificateDto>> HandleAsync(
        IssueCertificateCommand command,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<IssuedCertificateDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value == Guid.Empty)
        {
            return Result<IssuedCertificateDto>.Failure(Error.Unauthorized("USER_REQUIRED", "An authenticated issuer is required."));
        }

        if (!Enum.TryParse<CertificateType>(command.Type, true, out var type))
        {
            return Result<IssuedCertificateDto>.Failure(Error.Validation("INVALID_CERTIFICATE_TYPE", "Certificate type must be Bonafide or Transfer."));
        }

        var existing = await _db.CertificateIssuances.AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId.Value && x.OperationId == command.OpId, cancellationToken);
        if (existing is not null)
        {
            return Result<IssuedCertificateDto>.Success(Map(existing));
        }

        var student = await _db.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId.Value && s.Id == command.StudentId, cancellationToken);
        if (student is null)
        {
            return Result<IssuedCertificateDto>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        var issuanceId = Guid.CreateVersion7();
        var certificateNumber = CertificateIssuance.CreateCertificateNumber(issuanceId, type);

        var generated = type == CertificateType.Transfer
            ? await _transferGenerator.HandleAsync(
                new GenerateTransferCertificateQuery(command.StudentId, command.ClassName, command.Details, command.Language, certificateNumber),
                cancellationToken)
            : await _bonafideGenerator.HandleAsync(
                new GenerateBonafideCertificateQuery(command.StudentId, command.ClassName, command.AcademicYear ?? string.Empty, command.Details, command.Language, certificateNumber),
                cancellationToken);

        if (!generated.IsSuccess)
        {
            return Result<IssuedCertificateDto>.Failure(generated.Error);
        }

        var issuance = CertificateIssuance.Create(
            issuanceId,
            command.OpId,
            certificateNumber,
            tenantId.Value,
            student.Id,
            student.FullName,
            student.AdmissionNumber,
            type,
            command.ClassName,
            command.Details,
            type == CertificateType.Bonafide ? command.AcademicYear : null,
            command.Language,
            _currentUser.UserId.Value,
            generated.Value);

        await _db.CertificateIssuances.AddAsync(issuance, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<IssuedCertificateDto>.Success(Map(issuance));
    }

    internal static IssuedCertificateDto Map(CertificateIssuance issuance) => new(
        issuance.Id,
        issuance.StudentId,
        issuance.StudentName,
        issuance.AdmissionNumber,
        issuance.Type.ToString(),
        issuance.CertificateNumber,
        issuance.ClassName,
        issuance.Details,
        issuance.AcademicYear,
        issuance.Language,
        issuance.IssuedAt,
        issuance.IssuedByUserId);
}

public record GetCertificateIssuancesQuery(Guid? StudentId = null, string? Type = null) : IQuery<List<IssuedCertificateDto>>;

public class GetCertificateIssuancesQueryHandler : IQueryHandler<GetCertificateIssuancesQuery, List<IssuedCertificateDto>>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetCertificateIssuancesQueryHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<IssuedCertificateDto>>> HandleAsync(
        GetCertificateIssuancesQuery query,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<List<IssuedCertificateDto>>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var dbQuery = _db.CertificateIssuances.AsNoTracking().Where(x => x.TenantId == tenantId.Value);
        if (query.StudentId.HasValue) dbQuery = dbQuery.Where(x => x.StudentId == query.StudentId.Value);
        if (Enum.TryParse<CertificateType>(query.Type, true, out var type)) dbQuery = dbQuery.Where(x => x.Type == type);

        var items = await dbQuery.OrderByDescending(x => x.IssuedAt).Take(200).ToListAsync(cancellationToken);
        return Result<List<IssuedCertificateDto>>.Success(items.Select(IssueCertificateCommandHandler.Map).ToList());
    }
}

public record GetIssuedCertificateDocumentQuery(Guid IssuanceId) : IQuery<IssuedCertificateDocumentDto>;

public class GetIssuedCertificateDocumentQueryHandler : IQueryHandler<GetIssuedCertificateDocumentQuery, IssuedCertificateDocumentDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public GetIssuedCertificateDocumentQueryHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<IssuedCertificateDocumentDto>> HandleAsync(
        GetIssuedCertificateDocumentQuery query,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<IssuedCertificateDocumentDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var issuance = await _db.CertificateIssuances.AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId.Value && x.Id == query.IssuanceId, cancellationToken);
        if (issuance is null)
        {
            return Result<IssuedCertificateDocumentDto>.Failure(Error.NotFound("CERTIFICATE_NOT_FOUND", "Issued certificate not found."));
        }

        return Result<IssuedCertificateDocumentDto>.Success(new IssuedCertificateDocumentDto(
            issuance.Id,
            issuance.CertificateNumber,
            issuance.Type.ToString(),
            issuance.PdfBytes));
    }
}
