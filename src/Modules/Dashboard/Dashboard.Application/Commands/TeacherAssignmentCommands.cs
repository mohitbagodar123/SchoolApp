using FluentValidation;
using Microsoft.EntityFrameworkCore;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.Dashboard.Application.Common;
using School.Dashboard.Contracts.DTOs;
using School.Dashboard.Domain.Entities;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Dashboard.Application.Commands;

public record AssignTeacherCommand(
    Guid ClassRoomId,
    Guid SectionId,
    Guid TeacherUserId,
    Guid? SubjectId = null,
    bool IsClassTeacher = false) : ICommand<TeacherAssignmentDto>;

public class AssignTeacherCommandValidator : AbstractValidator<AssignTeacherCommand>
{
    public AssignTeacherCommandValidator()
    {
        RuleFor(x => x.ClassRoomId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.TeacherUserId).NotEmpty();
    }
}

public class AssignTeacherCommandHandler : ICommandHandler<AssignTeacherCommand, TeacherAssignmentDto>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;

    public AssignTeacherCommandHandler(
        IDashboardDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IAuditWriter auditWriter)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
    }

    public async Task<Result<TeacherAssignmentDto>> HandleAsync(AssignTeacherCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<TeacherAssignmentDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        // ADM-002: If designating class teacher, ensure previous class teacher for this section is unflagged
        if (command.IsClassTeacher)
        {
            var existingClassTeacher = await _db.TeacherAssignments
                .FirstOrDefaultAsync(a => a.TenantId == tenantId.Value &&
                                          a.SectionId == command.SectionId &&
                                          a.IsClassTeacher, cancellationToken);

            if (existingClassTeacher != null && existingClassTeacher.TeacherUserId != command.TeacherUserId)
            {
                existingClassTeacher.SetClassTeacher(false);
            }
        }

        var assignment = await _db.TeacherAssignments
            .FirstOrDefaultAsync(a => a.TenantId == tenantId.Value &&
                                      a.SectionId == command.SectionId &&
                                      a.TeacherUserId == command.TeacherUserId &&
                                      a.SubjectId == command.SubjectId, cancellationToken);

        if (assignment == null)
        {
            assignment = TeacherAssignment.Create(
                tenantId.Value,
                command.ClassRoomId,
                command.SectionId,
                command.TeacherUserId,
                command.SubjectId,
                command.IsClassTeacher);

            await _db.TeacherAssignments.AddAsync(assignment, cancellationToken);
        }
        else
        {
            assignment.SetClassTeacher(command.IsClassTeacher);
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Audit entry per ADM-004
        await _auditWriter.WriteAsync(new CreateAuditEntryDto(
            tenantId.Value,
            _currentUser.UserId,
            _currentUser.Role ?? "Admin",
            "TEACHER_ASSIGNED",
            nameof(TeacherAssignment),
            assignment.Id.ToString(),
            AfterStateJson: System.Text.Json.JsonSerializer.Serialize(new { command.TeacherUserId, command.SectionId, command.IsClassTeacher })),
            cancellationToken);

        var dto = new TeacherAssignmentDto(
            assignment.Id,
            assignment.ClassRoomId,
            assignment.SectionId,
            assignment.SubjectId,
            assignment.TeacherUserId,
            assignment.IsClassTeacher);

        return Result<TeacherAssignmentDto>.Success(dto);
    }
}

public record RemoveTeacherAssignmentCommand(Guid AssignmentId) : ICommand<bool>;

public class RemoveTeacherAssignmentCommandHandler : ICommandHandler<RemoveTeacherAssignmentCommand, bool>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;

    public RemoveTeacherAssignmentCommandHandler(IDashboardDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> HandleAsync(RemoveTeacherAssignmentCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var assignment = await _db.TeacherAssignments
            .FirstOrDefaultAsync(a => a.Id == command.AssignmentId && a.TenantId == tenantId.Value, cancellationToken);

        if (assignment == null)
        {
            return Result<bool>.Failure(Error.NotFound("ASSIGNMENT_NOT_FOUND", "Teacher assignment not found."));
        }

        _db.TeacherAssignments.Remove(assignment);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record CreateSubstituteGrantCommand(
    Guid SectionId,
    Guid SubstituteTeacherUserId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason) : ICommand<SubstituteGrantDto>;

public class CreateSubstituteGrantCommandHandler : ICommandHandler<CreateSubstituteGrantCommand, SubstituteGrantDto>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;

    public CreateSubstituteGrantCommandHandler(
        IDashboardDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IAuditWriter auditWriter)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
    }

    public async Task<Result<SubstituteGrantDto>> HandleAsync(CreateSubstituteGrantCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SubstituteGrantDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (command.EndDate < command.StartDate)
        {
            return Result<SubstituteGrantDto>.Failure(Error.Validation("INVALID_DATES", "End date cannot be earlier than start date."));
        }

        var grant = SubstituteGrant.Create(
            tenantId.Value,
            command.SectionId,
            command.SubstituteTeacherUserId,
            command.StartDate,
            command.EndDate,
            command.Reason);

        await _db.SubstituteGrants.AddAsync(grant, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await _auditWriter.WriteAsync(new CreateAuditEntryDto(
            tenantId.Value,
            _currentUser.UserId,
            _currentUser.Role ?? "Admin",
            "SUBSTITUTE_GRANTED",
            nameof(SubstituteGrant),
            grant.Id.ToString(),
            AfterStateJson: System.Text.Json.JsonSerializer.Serialize(new { Substitute = command.SubstituteTeacherUserId, From = command.StartDate, To = command.EndDate })),
            cancellationToken);

        var dto = new SubstituteGrantDto(
            grant.Id,
            grant.SectionId,
            grant.SubstituteTeacherUserId,
            grant.StartDate,
            grant.EndDate,
            grant.Reason,
            grant.IsActive);

        return Result<SubstituteGrantDto>.Success(dto);
    }
}

public record RevokeSubstituteGrantCommand(Guid GrantId) : ICommand<bool>;

public class RevokeSubstituteGrantCommandHandler : ICommandHandler<RevokeSubstituteGrantCommand, bool>
{
    private readonly IDashboardDbContext _db;
    private readonly ITenantContext _tenantContext;

    public RevokeSubstituteGrantCommandHandler(IDashboardDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> HandleAsync(RevokeSubstituteGrantCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var grant = await _db.SubstituteGrants
            .FirstOrDefaultAsync(g => g.Id == command.GrantId && g.TenantId == tenantId.Value, cancellationToken);

        if (grant == null)
        {
            return Result<bool>.Failure(Error.NotFound("GRANT_NOT_FOUND", "Substitute grant not found."));
        }

        grant.Revoke();
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
