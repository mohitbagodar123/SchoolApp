using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Records.Application.Common;
using School.Records.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Records.Application.Commands.Students;

public record StudentElectivesDto(
    Guid StudentId,
    Guid AcademicYearId,
    List<Guid> SubjectIds);

public record SectionStudentElectivesItemDto(
    Guid StudentId,
    string AdmissionNumber,
    string FullName,
    string? RollNumber,
    List<Guid> SubjectIds);

public record SectionElectivesDto(
    Guid SectionId,
    Guid AcademicYearId,
    List<SectionStudentElectivesItemDto> Students);

public record GetStudentElectivesQuery(Guid StudentId, Guid? AcademicYearId = null) : IQuery<StudentElectivesDto>;

public class GetStudentElectivesQueryHandler : IQueryHandler<GetStudentElectivesQuery, StudentElectivesDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ISchoolStructureDirectory? _structureDirectory;

    public GetStudentElectivesQueryHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ISchoolStructureDirectory? structureDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _structureDirectory = structureDirectory;
    }

    public async Task<Result<StudentElectivesDto>> HandleAsync(GetStudentElectivesQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StudentElectivesDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var academicYearId = query.AcademicYearId
            ?? (_structureDirectory is not null
                ? await _structureDirectory.GetActiveAcademicYearIdAsync(tenantId.Value, cancellationToken)
                : null)
            ?? Guid.Empty;

        var subjectIds = await _db.StudentElectives
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId.Value &&
                        e.StudentId == query.StudentId &&
                        (academicYearId == Guid.Empty || e.AcademicYearId == academicYearId))
            .Select(e => e.SubjectId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return Result<StudentElectivesDto>.Success(new StudentElectivesDto(query.StudentId, academicYearId, subjectIds));
    }
}

public record SetStudentElectivesCommand(
    Guid StudentId,
    List<Guid> SubjectIds,
    Guid? AcademicYearId = null) : ICommand<StudentElectivesDto>;

public class SetStudentElectivesCommandValidator : AbstractValidator<SetStudentElectivesCommand>
{
    public SetStudentElectivesCommandValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.SubjectIds).NotNull();
    }
}

public class SetStudentElectivesCommandHandler : ICommandHandler<SetStudentElectivesCommand, StudentElectivesDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<SetStudentElectivesCommandHandler> _logger;
    private readonly ISchoolStructureDirectory? _structureDirectory;

    public SetStudentElectivesCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<SetStudentElectivesCommandHandler> logger,
        ISchoolStructureDirectory? structureDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
        _structureDirectory = structureDirectory;
    }

    public async Task<Result<StudentElectivesDto>> HandleAsync(SetStudentElectivesCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<StudentElectivesDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var studentExists = await _db.Students
            .AnyAsync(s => s.Id == command.StudentId && s.TenantId == tenantId.Value && s.DeletedAt == null, cancellationToken);

        if (!studentExists)
        {
            return Result<StudentElectivesDto>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        var academicYearId = command.AcademicYearId
            ?? (_structureDirectory is not null
                ? await _structureDirectory.GetActiveAcademicYearIdAsync(tenantId.Value, cancellationToken)
                : null)
            ?? Guid.Empty;

        var existing = await _db.StudentElectives
            .Where(e => e.TenantId == tenantId.Value &&
                        e.StudentId == command.StudentId &&
                        e.AcademicYearId == academicYearId)
            .ToListAsync(cancellationToken);

        var desired = command.SubjectIds.Where(id => id != Guid.Empty).Distinct().ToHashSet();
        var existingSet = existing.Select(e => e.SubjectId).ToHashSet();

        foreach (var item in existing.Where(e => !desired.Contains(e.SubjectId)))
        {
            _db.StudentElectives.Remove(item);
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var subjectId in desired.Where(id => !existingSet.Contains(id)))
        {
            _db.StudentElectives.Add(new StudentElective
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId.Value,
                StudentId = command.StudentId,
                SubjectId = subjectId,
                AcademicYearId = academicYearId,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated electives for student {StudentId} in tenant {TenantId} ({Count} subjects)",
            command.StudentId, tenantId.Value, desired.Count);

        return Result<StudentElectivesDto>.Success(new StudentElectivesDto(
            command.StudentId,
            academicYearId,
            desired.ToList()));
    }
}

public record GetSectionElectivesQuery(Guid SectionId, Guid? AcademicYearId = null) : IQuery<SectionElectivesDto>;

public class GetSectionElectivesQueryHandler : IQueryHandler<GetSectionElectivesQuery, SectionElectivesDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ISchoolStructureDirectory? _structureDirectory;

    public GetSectionElectivesQueryHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ISchoolStructureDirectory? structureDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _structureDirectory = structureDirectory;
    }

    public async Task<Result<SectionElectivesDto>> HandleAsync(GetSectionElectivesQuery query, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<SectionElectivesDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var academicYearId = query.AcademicYearId
            ?? (_structureDirectory is not null
                ? await _structureDirectory.GetActiveAcademicYearIdAsync(tenantId.Value, cancellationToken)
                : null)
            ?? Guid.Empty;

        var students = await _db.Students
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value &&
                        s.CurrentSectionId == query.SectionId &&
                        s.DeletedAt == null &&
                        s.IsActive)
            .OrderBy(s => s.RollNumber)
            .ThenBy(s => s.FirstName)
            .Select(s => new { s.Id, s.AdmissionNumber, FullName = (s.FirstName + " " + s.LastName).Trim(), s.RollNumber })
            .ToListAsync(cancellationToken);

        var studentIds = students.Select(s => s.Id).ToList();
        var electives = studentIds.Count == 0
            ? []
            : await _db.StudentElectives
                .AsNoTracking()
                .Where(e => e.TenantId == tenantId.Value &&
                            studentIds.Contains(e.StudentId) &&
                            (academicYearId == Guid.Empty || e.AcademicYearId == academicYearId))
                .ToListAsync(cancellationToken);

        var byStudent = electives
            .GroupBy(e => e.StudentId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.SubjectId).Distinct().ToList());

        var items = students
            .Select(s => new SectionStudentElectivesItemDto(
                s.Id,
                s.AdmissionNumber,
                s.FullName,
                s.RollNumber,
                byStudent.TryGetValue(s.Id, out var list) ? list : []))
            .ToList();

        return Result<SectionElectivesDto>.Success(new SectionElectivesDto(query.SectionId, academicYearId, items));
    }
}

public record BulkSetSectionElectivesCommand(
    Guid SectionId,
    Guid SubjectId,
    List<Guid> SelectedStudentIds,
    Guid? AcademicYearId = null) : ICommand<int>;

public class BulkSetSectionElectivesCommandValidator : AbstractValidator<BulkSetSectionElectivesCommand>
{
    public BulkSetSectionElectivesCommandValidator()
    {
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.SelectedStudentIds).NotNull();
    }
}

public class BulkSetSectionElectivesCommandHandler : ICommandHandler<BulkSetSectionElectivesCommand, int>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<BulkSetSectionElectivesCommandHandler> _logger;
    private readonly ISchoolStructureDirectory? _structureDirectory;

    public BulkSetSectionElectivesCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ILogger<BulkSetSectionElectivesCommandHandler> logger,
        ISchoolStructureDirectory? structureDirectory = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _logger = logger;
        _structureDirectory = structureDirectory;
    }

    public async Task<Result<int>> HandleAsync(BulkSetSectionElectivesCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<int>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var academicYearId = command.AcademicYearId
            ?? (_structureDirectory is not null
                ? await _structureDirectory.GetActiveAcademicYearIdAsync(tenantId.Value, cancellationToken)
                : null)
            ?? Guid.Empty;

        var sectionStudentIds = await _db.Students
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId.Value &&
                        s.CurrentSectionId == command.SectionId &&
                        s.DeletedAt == null &&
                        s.IsActive)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        if (sectionStudentIds.Count == 0)
        {
            return Result<int>.Success(0);
        }

        var sectionSet = sectionStudentIds.ToHashSet();
        var desiredSet = command.SelectedStudentIds.Where(sectionSet.Contains).ToHashSet();

        var existing = await _db.StudentElectives
            .Where(e => e.TenantId == tenantId.Value &&
                        e.SubjectId == command.SubjectId &&
                        e.AcademicYearId == academicYearId &&
                        sectionStudentIds.Contains(e.StudentId))
            .ToListAsync(cancellationToken);

        var existingStudents = existing.Select(e => e.StudentId).ToHashSet();

        foreach (var item in existing.Where(e => !desiredSet.Contains(e.StudentId)))
        {
            _db.StudentElectives.Remove(item);
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var studentId in desiredSet.Where(id => !existingStudents.Contains(id)))
        {
            _db.StudentElectives.Add(new StudentElective
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId.Value,
                StudentId = studentId,
                SubjectId = command.SubjectId,
                AcademicYearId = academicYearId,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Bulk updated elective {SubjectId} for section {SectionId}: {Count} students",
            command.SubjectId, command.SectionId, desiredSet.Count);

        return Result<int>.Success(desiredSet.Count);
    }
}
