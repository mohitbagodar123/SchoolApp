using FluentValidation;
using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Application.Queries.Timetable;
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
        RuleFor(x => x.PeriodNumber).InclusiveBetween(1, 12);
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

public record UpsertTimetableScheduleCommand(
    Guid? Id,
    string Name,
    string SessionType,
    List<int> WorkingDays,
    List<TimetablePeriodConfigDto> Periods,
    bool SetActive = false) : ICommand<TimetableScheduleProfileDto>;

public class UpsertTimetableScheduleCommandValidator : AbstractValidator<UpsertTimetableScheduleCommand>
{
    public UpsertTimetableScheduleCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SessionType).NotEmpty().Must(t => t is "Regular" or "Morning" or "Custom")
            .WithMessage("SessionType must be Regular, Morning, or Custom.");
        RuleFor(x => x.WorkingDays).NotEmpty();
        RuleForEach(x => x.WorkingDays).InclusiveBetween(1, 7);
        RuleFor(x => x.Periods).NotEmpty();
        RuleFor(x => x.Periods.Count).InclusiveBetween(1, 12);
        RuleForEach(x => x.Periods).ChildRules(p =>
        {
            p.RuleFor(c => c.PeriodNumber).InclusiveBetween(1, 12);
            p.RuleFor(c => c.Label).NotEmpty().MaximumLength(50);
            p.RuleFor(c => c.StartTime).NotEmpty().MaximumLength(10);
            p.RuleFor(c => c.EndTime).NotEmpty().MaximumLength(10);
        });
    }
}

public class UpsertTimetableScheduleCommandHandler : ICommandHandler<UpsertTimetableScheduleCommand, TimetableScheduleProfileDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public UpsertTimetableScheduleCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<TimetableScheduleProfileDto>> HandleAsync(UpsertTimetableScheduleCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<TimetableScheduleProfileDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var trimmedName = command.Name.Trim();
        var duplicateName = await _db.TimetableScheduleProfiles
            .AsNoTracking()
            .AnyAsync(p => p.TenantId == tenantId.Value &&
                           p.Name.ToLower() == trimmedName.ToLower() &&
                           (!command.Id.HasValue || p.Id != command.Id.Value),
                cancellationToken);

        if (duplicateName)
        {
            return Result<TimetableScheduleProfileDto>.Failure(Error.Conflict("SCHEDULE_NAME_EXISTS", $"A timetable schedule named '{trimmedName}' already exists."));
        }

        var workingDaysStr = string.Join(",", command.WorkingDays.Distinct().OrderBy(d => d));
        var now = DateTimeOffset.UtcNow;

        TimetableScheduleProfile? profile = null;
        if (command.Id.HasValue && command.Id.Value != Guid.Empty)
        {
            profile = await _db.TimetableScheduleProfiles
                .Include(p => p.Periods)
                .FirstOrDefaultAsync(p => p.Id == command.Id.Value && p.TenantId == tenantId.Value, cancellationToken);

            if (profile == null)
            {
                return Result<TimetableScheduleProfileDto>.Failure(Error.NotFound("SCHEDULE_NOT_FOUND", "Timetable schedule profile not found."));
            }
        }

        if (command.SetActive)
        {
            var others = await _db.TimetableScheduleProfiles
                .Where(p => p.TenantId == tenantId.Value && p.IsActive)
                .ToListAsync(cancellationToken);
            foreach (var other in others)
            {
                other.IsActive = false;
                other.UpdatedAt = now;
            }
        }

        var periods = command.Periods
            .OrderBy(p => p.PeriodNumber)
            .Select((p, idx) => new TimetablePeriodConfig
            {
                Id = Guid.CreateVersion7(),
                PeriodNumber = idx + 1,
                Label = p.Label.Trim(),
                StartTime = p.StartTime.Trim(),
                EndTime = p.EndTime.Trim(),
                BreakAfterLabel = string.IsNullOrWhiteSpace(p.BreakAfterLabel) ? null : p.BreakAfterLabel.Trim(),
                BreakAfterStartTime = string.IsNullOrWhiteSpace(p.BreakAfterStartTime) ? null : p.BreakAfterStartTime.Trim(),
                BreakAfterEndTime = string.IsNullOrWhiteSpace(p.BreakAfterEndTime) ? null : p.BreakAfterEndTime.Trim(),
                IsLunchBreak = p.IsLunchBreak,
            })
            .ToList();

        if (profile == null)
        {
            var hasAny = await _db.TimetableScheduleProfiles.AnyAsync(p => p.TenantId == tenantId.Value, cancellationToken);
            profile = new TimetableScheduleProfile
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId.Value,
                Name = trimmedName,
                SessionType = command.SessionType,
                IsActive = command.SetActive || !hasAny,
                WorkingDays = workingDaysStr,
                CreatedAt = now,
                UpdatedAt = now,
                Periods = periods,
            };
            _db.TimetableScheduleProfiles.Add(profile);
        }
        else
        {
            profile.Name = trimmedName;
            profile.SessionType = command.SessionType;
            profile.WorkingDays = workingDaysStr;
            if (command.SetActive)
            {
                profile.IsActive = true;
            }
            profile.UpdatedAt = now;
            profile.Periods.Clear();
            profile.Periods.AddRange(periods);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Result<TimetableScheduleProfileDto>.Success(TimetableScheduleQueryHelper.MapToDto(profile));
    }
}

public record ActivateTimetableScheduleCommand(Guid Id) : ICommand<TimetableScheduleProfileDto>;

public class ActivateTimetableScheduleCommandHandler : ICommandHandler<ActivateTimetableScheduleCommand, TimetableScheduleProfileDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public ActivateTimetableScheduleCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<TimetableScheduleProfileDto>> HandleAsync(ActivateTimetableScheduleCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<TimetableScheduleProfileDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var profiles = await _db.TimetableScheduleProfiles
            .Include(p => p.Periods)
            .Where(p => p.TenantId == tenantId.Value)
            .ToListAsync(cancellationToken);

        var target = profiles.FirstOrDefault(p => p.Id == command.Id);
        if (target == null)
        {
            return Result<TimetableScheduleProfileDto>.Failure(Error.NotFound("SCHEDULE_NOT_FOUND", "Timetable schedule profile not found."));
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var p in profiles)
        {
            p.IsActive = p.Id == command.Id;
            p.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Result<TimetableScheduleProfileDto>.Success(TimetableScheduleQueryHelper.MapToDto(target));
    }
}

public record DeleteTimetableScheduleCommand(Guid Id) : ICommand<bool>;

public class DeleteTimetableScheduleCommandHandler : ICommandHandler<DeleteTimetableScheduleCommand, bool>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public DeleteTimetableScheduleCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> HandleAsync(DeleteTimetableScheduleCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var target = await _db.TimetableScheduleProfiles
            .FirstOrDefaultAsync(p => p.Id == command.Id && p.TenantId == tenantId.Value, cancellationToken);

        if (target == null)
        {
            return Result<bool>.Failure(Error.NotFound("SCHEDULE_NOT_FOUND", "Timetable schedule profile not found."));
        }

        if (target.IsActive)
        {
            return Result<bool>.Failure(Error.Validation("CANNOT_DELETE_ACTIVE_SCHEDULE", "Activate another timetable schedule before deleting this one."));
        }

        _db.TimetableScheduleProfiles.Remove(target);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
