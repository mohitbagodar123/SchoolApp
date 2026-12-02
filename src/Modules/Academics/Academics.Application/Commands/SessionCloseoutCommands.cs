using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Contracts;
using School.Academics.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Commands;

public record BulkPublishSessionReportCardsCommand(
    Guid ExamId,
    List<Guid> SectionIds,
    string Language = "en") : ICommand<BulkReportCardResultDto>;

public class BulkPublishSessionReportCardsCommandHandler : ICommandHandler<BulkPublishSessionReportCardsCommand, BulkReportCardResultDto>
{
    private readonly ICommandDispatcher _dispatcher;

    public BulkPublishSessionReportCardsCommandHandler(ICommandDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public async Task<Result<BulkReportCardResultDto>> HandleAsync(
        BulkPublishSessionReportCardsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.SectionIds.Count == 0)
        {
            return Result<BulkReportCardResultDto>.Failure(Error.Validation("SECTIONS_REQUIRED", "At least one section ID is required."));
        }

        int sectionsProcessed = 0;
        int cardsGenerated = 0;

        foreach (var sectionId in command.SectionIds.Distinct())
        {
            var res = await _dispatcher.SendAsync(new GenerateReportCardsCommand(command.ExamId, sectionId, command.Language), cancellationToken);
            if (res.IsSuccess)
            {
                sectionsProcessed++;
                cardsGenerated += res.Value.Count;
            }
        }

        return Result<BulkReportCardResultDto>.Success(new BulkReportCardResultDto(sectionsProcessed, cardsGenerated));
    }
}

public record CloneTimetableToYearCommand(
    Guid SourceAcademicYearId,
    Guid TargetAcademicYearId) : ICommand<CloneTimetableResultDto>;

public class CloneTimetableToYearCommandHandler : ICommandHandler<CloneTimetableToYearCommand, CloneTimetableResultDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public CloneTimetableToYearCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<CloneTimetableResultDto>> HandleAsync(
        CloneTimetableToYearCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<CloneTimetableResultDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (command.SourceAcademicYearId == command.TargetAcademicYearId)
        {
            return Result<CloneTimetableResultDto>.Failure(Error.Validation("SAME_YEAR", "Source and target academic years must be different."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var sourceSlots = await _db.TimetableSlots
            .AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.AcademicYearId == command.SourceAcademicYearId)
            .ToListAsync(cancellationToken);

        var existingTargetKeys = await _db.TimetableSlots
            .AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.AcademicYearId == command.TargetAcademicYearId)
            .Select(t => new { t.SectionId, t.DayOfWeek, t.PeriodNumber })
            .ToListAsync(cancellationToken);

        var existingSet = existingTargetKeys
            .Select(k => (k.SectionId, k.DayOfWeek, k.PeriodNumber))
            .ToHashSet();

        int copied = 0;
        int skipped = 0;
        var now = DateTimeOffset.UtcNow;

        foreach (var src in sourceSlots)
        {
            if (existingSet.Contains((src.SectionId, src.DayOfWeek, src.PeriodNumber)))
            {
                skipped++;
                continue;
            }

            _db.TimetableSlots.Add(new TimetableSlot
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId,
                AcademicYearId = command.TargetAcademicYearId,
                ClassRoomId = src.ClassRoomId,
                SectionId = src.SectionId,
                DayOfWeek = src.DayOfWeek,
                PeriodNumber = src.PeriodNumber,
                StartTime = src.StartTime,
                EndTime = src.EndTime,
                SubjectId = src.SubjectId,
                SubjectName = src.SubjectName,
                SubjectCode = src.SubjectCode,
                TeacherStaffId = src.TeacherStaffId,
                TeacherName = src.TeacherName,
                RoomNumber = src.RoomNumber,
                CreatedAt = now,
                UpdatedAt = now
            });
            copied++;
        }

        if (copied > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result<CloneTimetableResultDto>.Success(new CloneTimetableResultDto(copied, skipped));
    }
}
