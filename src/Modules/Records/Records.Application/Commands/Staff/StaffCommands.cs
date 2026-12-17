using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Contracts;
using School.Records.Application.Common;
using School.Records.Contracts.DTOs;
using School.Records.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Commands.Staff;

public record CreateStaffCommand(
    string EmployeeCode,
    string FirstName,
    string LastName,
    string Email,
    string Mobile,
    string Role = "Teacher",
    string? Designation = null,
    string? PhotoUrl = null,
    bool CreateLoginAccount = true,
    string? TemporaryPassword = null) : ICommand<StaffDto>;

public class CreateStaffCommandValidator : AbstractValidator<CreateStaffCommand>
{
    public CreateStaffCommandValidator()
    {
        RuleFor(x => x.EmployeeCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Mobile).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Role).NotEmpty().MaximumLength(50);
        RuleFor(x => x.TemporaryPassword)
            .MinimumLength(8)
            .MaximumLength(128)
            .When(x => !string.IsNullOrWhiteSpace(x.TemporaryPassword));
    }
}

public class CreateStaffCommandHandler : ICommandHandler<CreateStaffCommand, StaffDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<CreateStaffCommandHandler> _logger;
    private readonly IUserProvisioningService? _userProvisioningService;

    public CreateStaffCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<CreateStaffCommandHandler> logger,
        IUserProvisioningService? userProvisioningService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
        _userProvisioningService = userProvisioningService;
    }

    public async Task<Result<StaffDto>> HandleAsync(CreateStaffCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StaffDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var normalizedCode = command.EmployeeCode.Trim().ToUpperInvariant();
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var normalizedMobile = command.Mobile.Trim();

        var exists = await _db.Staff.AnyAsync(s =>
            s.TenantId == tenantId.Value &&
            s.EmployeeCode == normalizedCode &&
            s.DeletedAt == null,
            cancellationToken);

        if (exists)
        {
            return Result<StaffDto>.Failure(Error.Conflict("STAFF_CODE_EXISTS", $"Staff with employee code '{command.EmployeeCode}' already exists."));
        }

        var duplicateEmail = await _db.Staff.AnyAsync(s =>
            s.TenantId == tenantId.Value &&
            s.Email == normalizedEmail &&
            s.DeletedAt == null,
            cancellationToken);

        if (duplicateEmail)
        {
            return Result<StaffDto>.Failure(Error.Conflict("STAFF_EMAIL_EXISTS", $"A staff member with email '{normalizedEmail}' already exists in this school."));
        }

        var duplicateMobile = await _db.Staff.AnyAsync(s =>
            s.TenantId == tenantId.Value &&
            s.Mobile == normalizedMobile &&
            s.DeletedAt == null,
            cancellationToken);

        if (duplicateMobile)
        {
            return Result<StaffDto>.Failure(Error.Conflict("STAFF_MOBILE_EXISTS", $"A staff member with mobile '{normalizedMobile}' already exists in this school."));
        }

        var staff = new Domain.Entities.Staff
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId.Value,
            EmployeeCode = normalizedCode,
            FirstName = command.FirstName.Trim(),
            LastName = command.LastName.Trim(),
            Email = normalizedEmail,
            Mobile = normalizedMobile,
            Role = command.Role.Trim(),
            Designation = command.Designation?.Trim(),
            PhotoUrl = string.IsNullOrWhiteSpace(command.PhotoUrl) ? null : command.PhotoUrl.Trim(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        StaffCredentialsDto? credentials = null;
        if (command.CreateLoginAccount && _userProvisioningService is not null)
        {
            var provResult = await _userProvisioningService.ProvisionOrResetStaffAsync(
                new ProvisionStaffAccountRequest(
                    tenantId.Value,
                    staff.Id,
                    staff.Email,
                    staff.Mobile,
                    staff.Role,
                    command.TemporaryPassword,
                    MustChangePassword: true,
                    OverwriteExistingPassword: false),
                cancellationToken);

            if (!provResult.IsSuccess)
            {
                return Result<StaffDto>.Failure(provResult.Error);
            }

            credentials = new StaffCredentialsDto(
                provResult.Value.Email,
                provResult.Value.TemporaryPassword,
                provResult.Value.MustChangePassword,
                provResult.Value.ExistingAccountLinked);
        }

        _db.Staff.Add(staff);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Staff {StaffId} created in tenant {TenantId}", staff.Id, tenantId.Value);

        return Result<StaffDto>.Success(new StaffDto(
            staff.Id,
            staff.EmployeeCode,
            staff.FirstName,
            staff.LastName,
            staff.FullName,
            staff.Email,
            staff.Mobile,
            staff.Role,
            staff.Designation,
            staff.PhotoUrl,
            credentials));
    }
}

public record UpdateStaffCommand(
    Guid StaffId,
    string EmployeeCode,
    string FirstName,
    string LastName,
    string Email,
    string Mobile,
    string Role = "Teacher",
    string? Designation = null,
    string? PhotoUrl = null) : ICommand<StaffDto>;

public class UpdateStaffCommandValidator : AbstractValidator<UpdateStaffCommand>
{
    public UpdateStaffCommandValidator()
    {
        RuleFor(x => x.StaffId).NotEmpty();
        RuleFor(x => x.EmployeeCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Mobile).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Role).NotEmpty().MaximumLength(50);
    }
}

public class UpdateStaffCommandHandler : ICommandHandler<UpdateStaffCommand, StaffDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<UpdateStaffCommandHandler> _logger;
    private readonly IUserProvisioningService? _userProvisioningService;

    public UpdateStaffCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<UpdateStaffCommandHandler> logger,
        IUserProvisioningService? userProvisioningService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
        _userProvisioningService = userProvisioningService;
    }

    public async Task<Result<StaffDto>> HandleAsync(UpdateStaffCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StaffDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var staff = await _db.Staff.FirstOrDefaultAsync(s =>
            s.Id == command.StaffId &&
            s.TenantId == tenantId.Value &&
            s.DeletedAt == null,
            cancellationToken);

        if (staff is null)
        {
            return Result<StaffDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff member not found."));
        }

        var normalizedCode = command.EmployeeCode.Trim().ToUpperInvariant();
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var normalizedMobile = command.Mobile.Trim();

        var duplicateCode = await _db.Staff.AnyAsync(s =>
            s.Id != staff.Id &&
            s.TenantId == tenantId.Value &&
            s.EmployeeCode == normalizedCode &&
            s.DeletedAt == null,
            cancellationToken);

        if (duplicateCode)
        {
            return Result<StaffDto>.Failure(Error.Conflict("STAFF_CODE_EXISTS", $"Staff with employee code '{command.EmployeeCode}' already exists."));
        }

        var duplicateEmail = await _db.Staff.AnyAsync(s =>
            s.Id != staff.Id &&
            s.TenantId == tenantId.Value &&
            s.Email == normalizedEmail &&
            s.DeletedAt == null,
            cancellationToken);

        if (duplicateEmail)
        {
            return Result<StaffDto>.Failure(Error.Conflict("STAFF_EMAIL_EXISTS", $"A staff member with email '{normalizedEmail}' already exists in this school."));
        }

        var duplicateMobile = await _db.Staff.AnyAsync(s =>
            s.Id != staff.Id &&
            s.TenantId == tenantId.Value &&
            s.Mobile == normalizedMobile &&
            s.DeletedAt == null,
            cancellationToken);

        if (duplicateMobile)
        {
            return Result<StaffDto>.Failure(Error.Conflict("STAFF_MOBILE_EXISTS", $"A staff member with mobile '{normalizedMobile}' already exists in this school."));
        }

        if (_userProvisioningService is not null)
        {
            var syncResult = await _userProvisioningService.SyncStaffIdentityAsync(
                tenantId.Value,
                staff.Id,
                normalizedEmail,
                normalizedMobile,
                command.Role,
                cancellationToken);

            if (!syncResult.IsSuccess)
            {
                return Result<StaffDto>.Failure(syncResult.Error);
            }
        }

        staff.UpdateProfile(
            normalizedCode,
            command.FirstName,
            command.LastName,
            normalizedEmail,
            normalizedMobile,
            command.Role,
            command.Designation,
            command.PhotoUrl);

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Staff {StaffId} updated in tenant {TenantId}", staff.Id, tenantId.Value);

        return Result<StaffDto>.Success(new StaffDto(
            staff.Id,
            staff.EmployeeCode,
            staff.FirstName,
            staff.LastName,
            staff.FullName,
            staff.Email,
            staff.Mobile,
            staff.Role,
            staff.Designation,
            staff.PhotoUrl));
    }
}

public record AssignTeacherCommand(
    Guid StaffId,
    Guid SectionId,
    Guid? SubjectId = null,
    bool IsClassTeacher = false) : ICommand<TeachingAssignmentDto>;

public class AssignTeacherCommandValidator : AbstractValidator<AssignTeacherCommand>
{
    public AssignTeacherCommandValidator()
    {
        RuleFor(x => x.StaffId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
    }
}

public class AssignTeacherCommandHandler : ICommandHandler<AssignTeacherCommand, TeachingAssignmentDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<AssignTeacherCommandHandler> _logger;

    public AssignTeacherCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<AssignTeacherCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<TeachingAssignmentDto>> HandleAsync(AssignTeacherCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<TeachingAssignmentDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var staff = await _db.Staff.FirstOrDefaultAsync(s =>
            s.Id == command.StaffId &&
            s.TenantId == tenantId.Value &&
            s.DeletedAt == null,
            cancellationToken);

        if (staff == null)
        {
            return Result<TeachingAssignmentDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff member not found."));
        }

        // If assigning as Class Teacher, unassign any existing class teacher for this section
        if (command.IsClassTeacher)
        {
            var existingClassTeachers = await _db.TeachingAssignments
                .Where(t => t.TenantId == tenantId.Value && t.SectionId == command.SectionId && t.IsClassTeacher)
                .ToListAsync(cancellationToken);

            foreach (var existing in existingClassTeachers)
            {
                existing.IsClassTeacher = false;
                existing.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }

        var assignment = new TeachingAssignment
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId.Value,
            StaffId = command.StaffId,
            SectionId = command.SectionId,
            SubjectId = command.SubjectId,
            IsClassTeacher = command.IsClassTeacher,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _db.TeachingAssignments.Add(assignment);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Assigned staff {StaffId} to section {SectionId} (ClassTeacher: {IsClassTeacher})",
            command.StaffId, command.SectionId, command.IsClassTeacher);

        return Result<TeachingAssignmentDto>.Success(new TeachingAssignmentDto(
            assignment.Id,
            assignment.StaffId,
            assignment.SectionId,
            assignment.SubjectId,
            assignment.IsClassTeacher));
    }
}

public record RemoveTeachingAssignmentCommand(Guid AssignmentId) : ICommand<bool>;

public class RemoveTeachingAssignmentCommandHandler : ICommandHandler<RemoveTeachingAssignmentCommand, bool>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public RemoveTeachingAssignmentCommandHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> HandleAsync(RemoveTeachingAssignmentCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var assignment = await _db.TeachingAssignments.FirstOrDefaultAsync(t =>
            t.Id == command.AssignmentId &&
            t.TenantId == tenantId.Value,
            cancellationToken);

        if (assignment == null)
        {
            return Result<bool>.Failure(Error.NotFound("ASSIGNMENT_NOT_FOUND", "Teaching assignment not found."));
        }

        _db.TeachingAssignments.Remove(assignment);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record SoftDeleteStaffCommand(Guid StaffId) : ICommand<bool>;

public class SoftDeleteStaffCommandHandler : ICommandHandler<SoftDeleteStaffCommand, bool>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IUserProvisioningService? _userProvisioningService;

    public SoftDeleteStaffCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        IUserProvisioningService? userProvisioningService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _userProvisioningService = userProvisioningService;
    }

    public async Task<Result<bool>> HandleAsync(SoftDeleteStaffCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var staff = await _db.Staff.FirstOrDefaultAsync(s =>
            s.Id == command.StaffId &&
            s.TenantId == tenantId.Value &&
            s.DeletedAt == null,
            cancellationToken);

        if (staff == null)
        {
            return Result<bool>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff member not found."));
        }

        staff.SoftDelete();
        await _db.SaveChangesAsync(cancellationToken);

        if (_userProvisioningService is not null)
        {
            await _userProvisioningService.SuspendStaffMembershipAsync(tenantId.Value, staff.Id, cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}

public record IssueStaffCredentialsCommand(Guid StaffId, string? TemporaryPassword = null) : ICommand<StaffCredentialsDto>;

public class IssueStaffCredentialsCommandHandler : ICommandHandler<IssueStaffCredentialsCommand, StaffCredentialsDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IUserProvisioningService _userProvisioningService;

    public IssueStaffCredentialsCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        IUserProvisioningService userProvisioningService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _userProvisioningService = userProvisioningService;
    }

    public async Task<Result<StaffCredentialsDto>> HandleAsync(IssueStaffCredentialsCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StaffCredentialsDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var staff = await _db.Staff.AsNoTracking().FirstOrDefaultAsync(
            s => s.Id == command.StaffId && s.TenantId == tenantId.Value && s.DeletedAt == null,
            cancellationToken);

        if (staff is null)
        {
            return Result<StaffCredentialsDto>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff member not found."));
        }

        var provResult = await _userProvisioningService.ProvisionOrResetStaffAsync(
            new ProvisionStaffAccountRequest(
                tenantId.Value,
                staff.Id,
                staff.Email,
                staff.Mobile,
                staff.Role,
                command.TemporaryPassword,
                MustChangePassword: true,
                OverwriteExistingPassword: true),
            cancellationToken);

        if (!provResult.IsSuccess)
        {
            return Result<StaffCredentialsDto>.Failure(provResult.Error);
        }

        return Result<StaffCredentialsDto>.Success(new StaffCredentialsDto(
            provResult.Value.Email,
            provResult.Value.TemporaryPassword,
            provResult.Value.MustChangePassword,
            provResult.Value.ExistingAccountLinked));
    }
}

public record UpdateStaffPhotoCommand(Guid StaffId, string PhotoUrl) : ICommand<string>;

public class UpdateStaffPhotoCommandHandler : ICommandHandler<UpdateStaffPhotoCommand, string>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public UpdateStaffPhotoCommandHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<string>> HandleAsync(UpdateStaffPhotoCommand command, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<string>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context missing."));
        }

        var staff = await _db.Staff.FirstOrDefaultAsync(
            s => s.Id == command.StaffId && s.TenantId == _tenantContext.TenantId.Value && s.DeletedAt == null,
            cancellationToken);

        if (staff is null)
        {
            return Result<string>.Failure(Error.NotFound("STAFF_NOT_FOUND", "Staff member not found."));
        }

        staff.PhotoUrl = command.PhotoUrl.Trim();
        staff.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return Result<string>.Success(staff.PhotoUrl);
    }
}

public record UpdateStudentPhotoCommand(Guid StudentId, string PhotoUrl) : ICommand<string>;

public class UpdateStudentPhotoCommandHandler : ICommandHandler<UpdateStudentPhotoCommand, string>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public UpdateStudentPhotoCommandHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<string>> HandleAsync(UpdateStudentPhotoCommand command, CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<string>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context missing."));
        }

        var student = await _db.Students.FirstOrDefaultAsync(
            s => s.Id == command.StudentId && s.TenantId == _tenantContext.TenantId.Value && s.DeletedAt == null,
            cancellationToken);

        if (student is null)
        {
            return Result<string>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        student.PhotoUrl = command.PhotoUrl.Trim();
        student.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return Result<string>.Success(student.PhotoUrl);
    }
}
