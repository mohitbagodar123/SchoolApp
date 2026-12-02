using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Identity.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Academics.Application.Commands;

public record CreateExamCommand(
    Guid AcademicYearId,
    Guid? TermId,
    string Name,
    string Code,
    DateOnly StartDate,
    DateOnly EndDate) : ICommand<ExamDto>;

public class CreateExamCommandValidator : AbstractValidator<CreateExamCommand>
{
    public CreateExamCommandValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("End date must be greater than or equal to start date.");
    }
}

public class CreateExamCommandHandler : ICommandHandler<CreateExamCommand, ExamDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CreateExamCommandHandler> _logger;

    public CreateExamCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ILogger<CreateExamCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<Result<ExamDto>> HandleAsync(CreateExamCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ExamDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var exam = Exam.Create(
            tenantId.Value,
            command.AcademicYearId,
            command.TermId,
            command.Name,
            command.Code,
            command.StartDate,
            command.EndDate);

        await _db.Exams.AddAsync(exam, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = new ExamDto(
            exam.Id,
            exam.AcademicYearId,
            exam.TermId,
            exam.Name,
            exam.Code,
            exam.StartDate,
            exam.EndDate,
            exam.Status.ToString(),
            []);

        return Result<ExamDto>.Success(dto);
    }
}

public record AddExamSubjectCommand(
    Guid ExamId,
    Guid SubjectId,
    Guid ClassRoomId,
    decimal MaxMarks,
    decimal PassingMarks,
    decimal Weightage,
    int DisplayOrder = 0,
    DateOnly? ExamDate = null,
    string? StartTime = null,
    string? EndTime = null,
    string? RoomNumber = null) : ICommand<ExamSubjectDto>;

public class AddExamSubjectCommandValidator : AbstractValidator<AddExamSubjectCommand>
{
    public AddExamSubjectCommandValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.ClassRoomId).NotEmpty();
        RuleFor(x => x.MaxMarks).GreaterThan(0).WithMessage("Max marks must be greater than zero.");
        RuleFor(x => x.PassingMarks).GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(x => x.MaxMarks)
            .WithMessage("Passing marks must be between 0 and max marks.");
        RuleFor(x => x.Weightage).GreaterThan(0).LessThanOrEqualTo(100)
            .WithMessage("Weightage must be between 1 and 100.");
        RuleFor(x => x.StartTime).MaximumLength(20);
        RuleFor(x => x.EndTime).MaximumLength(20);
        RuleFor(x => x.RoomNumber).MaximumLength(50);
    }
}

public class AddExamSubjectCommandHandler : ICommandHandler<AddExamSubjectCommand, ExamSubjectDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<AddExamSubjectCommandHandler> _logger;

    public AddExamSubjectCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ILogger<AddExamSubjectCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<Result<ExamSubjectDto>> HandleAsync(AddExamSubjectCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ExamSubjectDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var exam = await _db.Exams.FirstOrDefaultAsync(e => e.Id == command.ExamId && e.TenantId == tenantId.Value, cancellationToken);
        if (exam == null)
        {
            return Result<ExamSubjectDto>.Failure(Error.NotFound("EXAM_NOT_FOUND", "Exam not found."));
        }

        var examSubject = ExamSubject.Create(
            tenantId.Value,
            command.ExamId,
            command.SubjectId,
            command.ClassRoomId,
            command.MaxMarks,
            command.PassingMarks,
            command.Weightage,
            command.DisplayOrder,
            command.ExamDate,
            command.StartTime,
            command.EndTime,
            command.RoomNumber);

        exam.AddSubject(examSubject);
        await _db.ExamSubjects.AddAsync(examSubject, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = new ExamSubjectDto(
            examSubject.Id,
            examSubject.ExamId,
            examSubject.SubjectId,
            "Subject",
            "SUB",
            examSubject.ClassRoomId,
            examSubject.MaxMarks,
            examSubject.PassingMarks,
            examSubject.Weightage,
            examSubject.DisplayOrder,
            examSubject.ExamDate,
            examSubject.StartTime,
            examSubject.EndTime,
            examSubject.RoomNumber);

        return Result<ExamSubjectDto>.Success(dto);
    }
}

public record UpdateExamSubjectCommand(
    Guid ExamId,
    Guid ExamSubjectId,
    Guid SubjectId,
    Guid ClassRoomId,
    decimal MaxMarks,
    decimal PassingMarks,
    decimal Weightage,
    int DisplayOrder = 0,
    DateOnly? ExamDate = null,
    string? StartTime = null,
    string? EndTime = null,
    string? RoomNumber = null) : ICommand<ExamSubjectDto>;

public class UpdateExamSubjectCommandValidator : AbstractValidator<UpdateExamSubjectCommand>
{
    public UpdateExamSubjectCommandValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty();
        RuleFor(x => x.ExamSubjectId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.ClassRoomId).NotEmpty();
        RuleFor(x => x.MaxMarks).GreaterThan(0).WithMessage("Max marks must be greater than zero.");
        RuleFor(x => x.PassingMarks).GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(x => x.MaxMarks)
            .WithMessage("Passing marks must be between 0 and max marks.");
        RuleFor(x => x.Weightage).GreaterThan(0).LessThanOrEqualTo(100)
            .WithMessage("Weightage must be between 1 and 100.");
        RuleFor(x => x.StartTime).MaximumLength(20);
        RuleFor(x => x.EndTime).MaximumLength(20);
        RuleFor(x => x.RoomNumber).MaximumLength(50);
    }
}

public class UpdateExamSubjectCommandHandler : ICommandHandler<UpdateExamSubjectCommand, ExamSubjectDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ISubjectDirectory _subjectDirectory;

    public UpdateExamSubjectCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ISubjectDirectory subjectDirectory)
    {
        _db = db;
        _tenantContext = tenantContext;
        _subjectDirectory = subjectDirectory;
    }

    public async Task<Result<ExamSubjectDto>> HandleAsync(UpdateExamSubjectCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<ExamSubjectDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var examSubject = await _db.ExamSubjects
            .FirstOrDefaultAsync(
                s => s.Id == command.ExamSubjectId && s.ExamId == command.ExamId && s.TenantId == tenantId.Value,
                cancellationToken);

        if (examSubject == null)
        {
            return Result<ExamSubjectDto>.Failure(Error.NotFound("EXAM_SUBJECT_NOT_FOUND", "Exam subject schedule not found."));
        }

        examSubject.UpdateDetails(
            command.SubjectId,
            command.ClassRoomId,
            command.MaxMarks,
            command.PassingMarks,
            command.Weightage,
            command.DisplayOrder,
            command.ExamDate,
            command.StartTime,
            command.EndTime,
            command.RoomNumber);

        await _db.SaveChangesAsync(cancellationToken);

        var subjects = await _subjectDirectory.GetSubjectsAsync(tenantId.Value, cancellationToken);
        var subject = subjects.FirstOrDefault(s => s.Id == examSubject.SubjectId);

        var dto = new ExamSubjectDto(
            examSubject.Id,
            examSubject.ExamId,
            examSubject.SubjectId,
            subject?.Name ?? "Subject",
            subject?.Code ?? "SUB",
            examSubject.ClassRoomId,
            examSubject.MaxMarks,
            examSubject.PassingMarks,
            examSubject.Weightage,
            examSubject.DisplayOrder,
            examSubject.ExamDate,
            examSubject.StartTime,
            examSubject.EndTime,
            examSubject.RoomNumber);

        return Result<ExamSubjectDto>.Success(dto);
    }
}

public record DeleteExamSubjectCommand(
    Guid ExamId,
    Guid ExamSubjectId) : ICommand<bool>;

public class DeleteExamSubjectCommandValidator : AbstractValidator<DeleteExamSubjectCommand>
{
    public DeleteExamSubjectCommandValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty();
        RuleFor(x => x.ExamSubjectId).NotEmpty();
    }
}

public class DeleteExamSubjectCommandHandler : ICommandHandler<DeleteExamSubjectCommand, bool>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public DeleteExamSubjectCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<bool>> HandleAsync(DeleteExamSubjectCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var examSubject = await _db.ExamSubjects
            .FirstOrDefaultAsync(
                s => s.Id == command.ExamSubjectId && s.ExamId == command.ExamId && s.TenantId == tenantId.Value,
                cancellationToken);

        if (examSubject == null)
        {
            return Result<bool>.Failure(Error.NotFound("EXAM_SUBJECT_NOT_FOUND", "Exam subject schedule not found."));
        }

        var hasMarkSheet = await _db.MarkSheets
            .AnyAsync(m => m.ExamSubjectId == examSubject.Id && m.TenantId == tenantId.Value, cancellationToken);
        if (hasMarkSheet)
        {
            return Result<bool>.Failure(Error.Conflict(
                "EXAM_SUBJECT_IN_USE",
                "Cannot remove this scheduled subject because marks entry has already started for it."));
        }

        _db.ExamSubjects.Remove(examSubject);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

public record CreateOrUpdateGradeScaleCommand(
    string Name,
    string Type,
    bool IsDefault,
    List<GradeBandDto> Bands) : ICommand<GradeScaleDto>;

public class CreateOrUpdateGradeScaleCommandHandler : ICommandHandler<CreateOrUpdateGradeScaleCommand, GradeScaleDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public CreateOrUpdateGradeScaleCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<GradeScaleDto>> HandleAsync(CreateOrUpdateGradeScaleCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<GradeScaleDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        if (!Enum.TryParse<GradeScaleType>(command.Type, true, out var type))
        {
            type = GradeScaleType.Letter;
        }

        var bands = command.Bands.Select(b => new GradeBand
        {
            MinPercentage = b.MinPercentage,
            MaxPercentage = b.MaxPercentage,
            GradeLabel = b.GradeLabel,
            GradePoint = b.GradePoint,
            Description = b.Description
        }).ToList();

        var scale = GradeScale.Create(tenantId.Value, command.Name, type, command.IsDefault, bands);
        await _db.GradeScales.AddAsync(scale, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = new GradeScaleDto(
            scale.Id,
            scale.Name,
            scale.Type.ToString(),
            scale.IsDefault,
            scale.Bands.Select(b => new GradeBandDto(
                b.MinPercentage,
                b.MaxPercentage,
                b.GradeLabel,
                b.GradePoint,
                b.Description)).ToList());

        return Result<GradeScaleDto>.Success(dto);
    }
}
