using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.Identity.Contracts;
using School.Records.Application.Common;
using School.Records.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Commands.Students;

public record UpdateStudentSensitiveInfoCommand(
    Guid StudentId,
    string? MedicalNotes,
    string? DisabilityDetails,
    string? GovtIdNumber) : ICommand<bool>;

public class UpdateStudentSensitiveInfoCommandHandler : ICommandHandler<UpdateStudentSensitiveInfoCommand, bool>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ISensitiveDataEncryptor _encryptor;
    private readonly ILogger<UpdateStudentSensitiveInfoCommandHandler> _logger;
    private readonly IAuditWriter? _auditWriter;
    private readonly ICurrentUser? _currentUser;

    public UpdateStudentSensitiveInfoCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ISensitiveDataEncryptor encryptor,
        ILogger<UpdateStudentSensitiveInfoCommandHandler> logger,
        IAuditWriter? auditWriter = null,
        ICurrentUser? currentUser = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _encryptor = encryptor;
        _logger = logger;
        _auditWriter = auditWriter;
        _currentUser = currentUser;
    }

    public async Task<Result<bool>> HandleAsync(UpdateStudentSensitiveInfoCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == command.StudentId, cancellationToken);
        if (student is null)
        {
            return Result<bool>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        var sensitiveInfo = await _db.StudentSensitiveInfos
            .FirstOrDefaultAsync(s => s.StudentId == command.StudentId, cancellationToken);

        if (sensitiveInfo is null)
        {
            sensitiveInfo = new StudentSensitiveInfo
            {
                TenantId = currentTenantId,
                StudentId = command.StudentId
            };
            _db.StudentSensitiveInfos.Add(sensitiveInfo);
        }

        // STU-004: AES-256 encrypt medical and disability fields
        var encryptedMedical = string.IsNullOrWhiteSpace(command.MedicalNotes)
            ? null
            : _encryptor.Encrypt(command.MedicalNotes.Trim());

        var encryptedDisability = string.IsNullOrWhiteSpace(command.DisabilityDetails)
            ? null
            : _encryptor.Encrypt(command.DisabilityDetails.Trim());

        sensitiveInfo.Update(encryptedMedical, encryptedDisability, command.GovtIdNumber);
        await _db.SaveChangesAsync(cancellationToken);

        if (_auditWriter is not null)
        {
            await _auditWriter.WriteAsync(new CreateAuditEntryDto(
                currentTenantId,
                _currentUser?.UserId ?? Guid.Empty,
                _currentUser?.Role ?? "System",
                "SENSITIVE_INFO_UPDATED",
                "StudentSensitiveInfo",
                student.Id.ToString()), cancellationToken);
        }

        _logger.LogInformation("Updated encrypted sensitive info for student {StudentId}", student.Id);
        return Result<bool>.Success(true);
    }
}

public record StudentSensitiveInfoDto(
    Guid StudentId,
    string? MedicalNotes,
    string? DisabilityDetails,
    string? GovtIdMasked);

public record GetStudentSensitiveInfoQuery(Guid StudentId) : IQuery<StudentSensitiveInfoDto>;

public class GetStudentSensitiveInfoQueryHandler : IQueryHandler<GetStudentSensitiveInfoQuery, StudentSensitiveInfoDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ISensitiveDataEncryptor _encryptor;
    private readonly ILogger<GetStudentSensitiveInfoQueryHandler> _logger;
    private readonly IAuditWriter? _auditWriter;
    private readonly ICurrentUser? _currentUser;
    private readonly ITenantContext? _tenantContext;

    public GetStudentSensitiveInfoQueryHandler(
        IRecordsDbContext db,
        ISensitiveDataEncryptor encryptor,
        ILogger<GetStudentSensitiveInfoQueryHandler> logger,
        IAuditWriter? auditWriter = null,
        ICurrentUser? currentUser = null,
        ITenantContext? tenantContext = null)
    {
        _db = db;
        _encryptor = encryptor;
        _logger = logger;
        _auditWriter = auditWriter;
        _currentUser = currentUser;
        _tenantContext = tenantContext;
    }

    public async Task<Result<StudentSensitiveInfoDto>> HandleAsync(GetStudentSensitiveInfoQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var sensitive = await _db.StudentSensitiveInfos
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.StudentId == query.StudentId, cancellationToken);

        // STU-005: Persist audit trail for every read of sensitive fields
        if (_auditWriter is not null && _tenantContext?.TenantId is { } tid && tid != Guid.Empty)
        {
            await _auditWriter.WriteAsync(new CreateAuditEntryDto(
                tid,
                _currentUser?.UserId ?? Guid.Empty,
                _currentUser?.Role ?? "System",
                "SENSITIVE_INFO_READ",
                "StudentSensitiveInfo",
                query.StudentId.ToString()), cancellationToken);
        }

        _logger.LogWarning("AUDIT: Sensitive medical/ID fields read for student {StudentId} by actor {ActorUserId} at {Time}",
            query.StudentId, _currentUser?.UserId, DateTimeOffset.UtcNow);

        if (sensitive is null)
        {
            return Result<StudentSensitiveInfoDto>.Success(new StudentSensitiveInfoDto(
                query.StudentId,
                MedicalNotes: null,
                DisabilityDetails: null,
                GovtIdMasked: null));
        }

        var decryptedMedical = string.IsNullOrWhiteSpace(sensitive.MedicalNotesEncrypted)
            ? null
            : _encryptor.Decrypt(sensitive.MedicalNotesEncrypted);

        var decryptedDisability = string.IsNullOrWhiteSpace(sensitive.DisabilityEncrypted)
            ? null
            : _encryptor.Decrypt(sensitive.DisabilityEncrypted);

        return Result<StudentSensitiveInfoDto>.Success(new StudentSensitiveInfoDto(
            sensitive.StudentId,
            decryptedMedical,
            decryptedDisability,
            sensitive.GovtIdMasked));
    }
}
