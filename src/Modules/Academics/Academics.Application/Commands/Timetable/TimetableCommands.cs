using FluentValidation;
using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.Academics.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Commands.Timetable;

public record UpsertTimetableSlotCommand(
    Guid? Id,
    Guid AcademicYearId,
    Guid ClassRoomId,
    Guid SectionId,
    DayOfWeek DayOfWeek,
    int PeriodNumber,
    string StartTime,
    string EndTime,
    Guid SubjectId,
    string SubjectName,
    string SubjectCode,
    Guid TeacherStaffId,
    string TeacherName,
    string? RoomNumber) : ICommand<TimetableSlotDto>;

public class UpsertTimetableSlotCommandValidator : AbstractValidator<UpsertTimetableSlotCommand>
{
    public UpsertTimetableSlotCommandValidator()
    {
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.PeriodNumber).InclusiveBetween(1, 10);
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.TeacherStaffId).NotEmpty();
        RuleFor(x => x.TeacherName).NotEmpty();
    }
}

public class UpsertTimetableSlotCommandHandler : ICommandHandler<UpsertTimetableSlotCommand, TimetableSlotDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public UpsertTimetableSlotCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<TimetableSlotDto>> HandleAsync(UpsertTimetableSlotCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<TimetableSlotDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        // Clash Prevention: Check if teacher is already teaching another section at the same Day & Period
        var teacherClash = await _db.TimetableSlots
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.TenantId == tenantId.Value &&
                s.DayOfWeek == command.DayOfWeek &&
                s.PeriodNumber == command.PeriodNumber &&
                s.TeacherStaffId == command.TeacherStaffId &&
                s.SectionId != command.SectionId,
                cancellationToken);

        if (teacherClash != null)
        {
            return Result<TimetableSlotDto>.Failure(Error.Conflict(
                "TEACHER_SCHEDULE_CLASH",
                $"Teacher '{command.TeacherName}' is already teaching another classroom during {command.DayOfWeek} Period {command.PeriodNumber}."));
        }

        // Find existing slot for this section, day, and period
        var slot = await _db.TimetableSlots
            .FirstOrDefaultAsync(s =>
                s.TenantId == tenantId.Value &&
                s.SectionId == command.SectionId &&
                s.DayOfWeek == command.DayOfWeek &&
                s.PeriodNumber == command.PeriodNumber,
                cancellationToken);

        var now = DateTimeOffset.UtcNow;

        if (slot == null)
        {
            slot = new TimetableSlot
            {
                Id = command.Id ?? Guid.CreateVersion7(),
                TenantId = tenantId.Value,
                AcademicYearId = command.AcademicYearId,
                ClassRoomId = command.ClassRoomId,
                SectionId = command.SectionId,
                DayOfWeek = command.DayOfWeek,
                PeriodNumber = command.PeriodNumber,
                StartTime = command.StartTime,
                EndTime = command.EndTime,
                SubjectId = command.SubjectId,
                SubjectName = command.SubjectName,
                SubjectCode = command.SubjectCode,
                TeacherStaffId = command.TeacherStaffId,
                TeacherName = command.TeacherName,
                RoomNumber = command.RoomNumber,
                CreatedAt = now,
                UpdatedAt = now,
            };
            _db.TimetableSlots.Add(slot);
        }
        else
        {
            slot.AcademicYearId = command.AcademicYearId;
            slot.ClassRoomId = command.ClassRoomId;
            slot.StartTime = command.StartTime;
            slot.EndTime = command.EndTime;
            slot.SubjectId = command.SubjectId;
            slot.SubjectName = command.SubjectName;
            slot.SubjectCode = command.SubjectCode;
            slot.TeacherStaffId = command.TeacherStaffId;
            slot.TeacherName = command.TeacherName;
            slot.RoomNumber = command.RoomNumber;
            slot.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Result<TimetableSlotDto>.Success(new TimetableSlotDto(
            slot.Id,
            slot.AcademicYearId,
            slot.ClassRoomId,
            slot.SectionId,
            slot.DayOfWeek,
            slot.PeriodNumber,
            slot.StartTime,
            slot.EndTime,
            slot.SubjectId,
            slot.SubjectName,
            slot.SubjectCode,
            slot.TeacherStaffId,
            slot.TeacherName,
            slot.RoomNumber));
    }
}

public record DeleteTimetableSlotCommand(Guid Id) : ICommand<bool>;

public class DeleteTimetableSlotCommandHandler : ICommandHandler<DeleteTimetableSlotCommand, bool>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public DeleteTimetableSlotCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> HandleAsync(DeleteTimetableSlotCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var slot = await _db.TimetableSlots
            .FirstOrDefaultAsync(s => s.Id == command.Id && s.TenantId == tenantId.Value, cancellationToken);

        if (slot == null)
        {
            return Result<bool>.Failure(Error.NotFound("SLOT_NOT_FOUND", "Timetable slot not found."));
        }

        _db.TimetableSlots.Remove(slot);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record AssignTeacherSubstitutionCommand(
    DateOnly Date,
    Guid? TimetableSlotId,
    Guid SectionId,
    int PeriodNumber,
    string SubjectName,
    Guid OriginalTeacherStaffId,
    string OriginalTeacherName,
    Guid SubstituteTeacherStaffId,
    string SubstituteTeacherName,
    string Reason) : ICommand<TeacherSubstitutionDto>;

public class AssignTeacherSubstitutionCommandValidator : AbstractValidator<AssignTeacherSubstitutionCommand>
{
    public AssignTeacherSubstitutionCommandValidator()
    {
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.PeriodNumber).InclusiveBetween(1, 10);
        RuleFor(x => x.SubstituteTeacherStaffId).NotEmpty();
        RuleFor(x => x.SubstituteTeacherName).NotEmpty();
    }
}

public class AssignTeacherSubstitutionCommandHandler : ICommandHandler<AssignTeacherSubstitutionCommand, TeacherSubstitutionDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public AssignTeacherSubstitutionCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<TeacherSubstitutionDto>> HandleAsync(AssignTeacherSubstitutionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<TeacherSubstitutionDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        // Verify substitute is not the same as original
        if (command.OriginalTeacherStaffId == command.SubstituteTeacherStaffId)
        {
            return Result<TeacherSubstitutionDto>.Failure(Error.Validation("INVALID_SUBSTITUTE", "Substitute teacher cannot be the same as original teacher."));
        }

        var now = DateTimeOffset.UtcNow;
        var sub = new TeacherSubstitution
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId.Value,
            Date = command.Date,
            TimetableSlotId = command.TimetableSlotId,
            SectionId = command.SectionId,
            PeriodNumber = command.PeriodNumber,
            SubjectName = command.SubjectName,
            OriginalTeacherStaffId = command.OriginalTeacherStaffId,
            OriginalTeacherName = command.OriginalTeacherName,
            SubstituteTeacherStaffId = command.SubstituteTeacherStaffId,
            SubstituteTeacherName = command.SubstituteTeacherName,
            Reason = command.Reason,
            Status = "Assigned",
            CreatedAt = now,
            UpdatedAt = now,
        };

        _db.TeacherSubstitutions.Add(sub);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<TeacherSubstitutionDto>.Success(new TeacherSubstitutionDto(
            sub.Id,
            sub.Date,
            sub.TimetableSlotId,
            sub.SectionId,
            sub.PeriodNumber,
            sub.SubjectName,
            sub.OriginalTeacherStaffId,
            sub.OriginalTeacherName,
            sub.SubstituteTeacherStaffId,
            sub.SubstituteTeacherName,
            sub.Reason,
            sub.Status,
            sub.CreatedAt));
    }
}

public record CancelTeacherSubstitutionCommand(Guid Id) : ICommand<bool>;

public class CancelTeacherSubstitutionCommandHandler : ICommandHandler<CancelTeacherSubstitutionCommand, bool>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public CancelTeacherSubstitutionCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> HandleAsync(CancelTeacherSubstitutionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var sub = await _db.TeacherSubstitutions
            .FirstOrDefaultAsync(s => s.Id == command.Id && s.TenantId == tenantId.Value, cancellationToken);

        if (sub == null)
        {
            return Result<bool>.Failure(Error.NotFound("SUBSTITUTION_NOT_FOUND", "Substitution record not found."));
        }

        sub.Status = "Cancelled";
        sub.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
