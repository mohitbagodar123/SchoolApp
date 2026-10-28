using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Records.Application.Common;
using School.Records.Contracts.DTOs;
using School.Records.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Commands.Students;

public record CreateStudentCommand(
    string AdmissionNumber,
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    string Gender,
    Guid ClassRoomId,
    Guid SectionId,
    Guid? AcademicYearId,
    string? RollNumber,
    string? Address,
    string? PreviousSchool,
    string? PhotoUrl) : ICommand<StudentSummaryDto>;

public class CreateStudentCommandValidator : AbstractValidator<CreateStudentCommand>
{
    public CreateStudentCommandValidator()
    {
        RuleFor(x => x.AdmissionNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Gender).NotEmpty().Must(g => g is "Male" or "Female" or "Other");
        RuleFor(x => x.ClassRoomId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
    }
}

public class CreateStudentCommandHandler : ICommandHandler<CreateStudentCommand, StudentSummaryDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateStudentCommandHandler> _logger;

    public CreateStudentCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<CreateStudentCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<StudentSummaryDto>> HandleAsync(CreateStudentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StudentSummaryDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var currentTenantId = tenantId.Value;
        var admissionNoNormalized = command.AdmissionNumber.Trim().ToUpperInvariant();

        // Unique admission number check per tenant (STU-001)
        var existing = await _db.Students
            .FirstOrDefaultAsync(s => s.AdmissionNumber == admissionNoNormalized, cancellationToken);

        if (existing is not null)
        {
            return Result<StudentSummaryDto>.Failure(
                Error.Conflict("ADMISSION_NO_EXISTS", $"Student with admission number '{command.AdmissionNumber}' already exists."));
        }

        var student = new Student
        {
            TenantId = currentTenantId,
            AdmissionNumber = admissionNoNormalized,
            FirstName = command.FirstName.Trim(),
            LastName = command.LastName.Trim(),
            DateOfBirth = command.DateOfBirth,
            Gender = command.Gender,
            CurrentClassRoomId = command.ClassRoomId,
            CurrentSectionId = command.SectionId,
            RollNumber = command.RollNumber?.Trim(),
            Address = command.Address?.Trim(),
            PreviousSchool = command.PreviousSchool?.Trim(),
            PhotoUrl = command.PhotoUrl?.Trim(),
            IsActive = true
        };

        _db.Students.Add(student);

        // Initial enrollment if AcademicYearId is provided (STU-008)
        if (command.AcademicYearId.HasValue)
        {
            var enrollment = new StudentEnrollment
            {
                TenantId = currentTenantId,
                StudentId = student.Id,
                AcademicYearId = command.AcademicYearId.Value,
                ClassRoomId = command.ClassRoomId,
                SectionId = command.SectionId,
                RollNumber = command.RollNumber?.Trim(),
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
                Status = "Active"
            };
            _db.StudentEnrollments.Add(enrollment);
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created student '{FullName}' ({AdmissionNo}) for tenant {TenantId}",
            student.FullName, student.AdmissionNumber, currentTenantId);

        return Result<StudentSummaryDto>.Success(new StudentSummaryDto(
            student.Id,
            student.AdmissionNumber,
            student.FirstName,
            student.LastName,
            student.FullName,
            student.CurrentClassRoomId,
            student.CurrentSectionId,
            student.RollNumber,
            student.PhotoUrl,
            student.IsActive));
    }
}

public record SoftDeleteStudentCommand(Guid StudentId) : ICommand<bool>;

public class SoftDeleteStudentCommandHandler : ICommandHandler<SoftDeleteStudentCommand, bool>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<SoftDeleteStudentCommandHandler> _logger;

    public SoftDeleteStudentCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<SoftDeleteStudentCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(SoftDeleteStudentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var student = await _db.Students
            .FirstOrDefaultAsync(s => s.Id == command.StudentId, cancellationToken);

        if (student is null)
        {
            return Result<bool>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        // Soft delete per STU-007: keep history, hide from active lists
        student.SoftDelete();
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Soft-deleted student '{FullName}' ({StudentId})", student.FullName, student.Id);
        return Result<bool>.Success(true);
    }
}
