using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Academics.Application.Common;
using School.Academics.Contracts.DTOs;
using School.Academics.Contracts.Events;
using School.Academics.Domain.Entities;
using School.Academics.Domain.Enums;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;

namespace School.Academics.Application.Commands;

public record UpdateMarkSheetEntriesCommand(
    Guid MarkSheetId,
    List<MarksBulkUpdateItemDto> Entries) : ICommand<MarksBulkUpdateResultDto>;

public class UpdateMarkSheetEntriesCommandHandler : ICommandHandler<UpdateMarkSheetEntriesCommand, MarksBulkUpdateResultDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IStudentDirectory _studentDirectory;
    private readonly ILogger<UpdateMarkSheetEntriesCommandHandler> _logger;

    public UpdateMarkSheetEntriesCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IStudentDirectory studentDirectory,
        ILogger<UpdateMarkSheetEntriesCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _studentDirectory = studentDirectory;
        _logger = logger;
    }

    public async Task<Result<MarksBulkUpdateResultDto>> HandleAsync(UpdateMarkSheetEntriesCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<MarksBulkUpdateResultDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var sheet = await _db.MarkSheets
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s => s.Id == command.MarkSheetId && s.TenantId == tenantId.Value, cancellationToken);

        if (sheet == null)
        {
            return Result<MarksBulkUpdateResultDto>.Failure(Error.NotFound("SHEET_NOT_FOUND", "Mark sheet not found."));
        }

        // ACA-005: Submitted, approved, and published sheets are read-only
        if (sheet.Status != MarkSheetStatus.Draft)
        {
            return Result<MarksBulkUpdateResultDto>.Failure(
                Error.Validation("MARKS_SHEET_NOT_DRAFT", $"Cannot edit mark sheet in '{sheet.Status}' status. Reopen required."));
        }

        var examSubject = await _db.ExamSubjects
            .FirstOrDefaultAsync(es => es.Id == sheet.ExamSubjectId && es.TenantId == tenantId.Value, cancellationToken);

        if (examSubject == null)
        {
            return Result<MarksBulkUpdateResultDto>.Failure(Error.NotFound("EXAM_SUBJECT_NOT_FOUND", "Exam subject not found."));
        }

        // Fetch GradeScale for calculation
        var defaultScale = await _db.GradeScales
            .FirstOrDefaultAsync(g => g.TenantId == tenantId.Value && g.IsDefault, cancellationToken)
            ?? GradeScale.Create(tenantId.Value, "Default", GradeScaleType.Letter, true);

        var existingEntries = sheet.Entries.ToDictionary(e => e.StudentId);
        var conflicts = new List<MarksConflictItemDto>();
        var updatedEntries = new List<MarkEntryDto>();
        var userId = _currentUser.UserId ?? Guid.Empty;
        var userRole = _currentUser.Role ?? "Teacher";

        // Validate max marks per ACA-001
        foreach (var item in command.Entries)
        {
            if (item.MarksObtained.HasValue && (item.MarksObtained.Value < 0 || item.MarksObtained.Value > examSubject.MaxMarks))
            {
                return Result<MarksBulkUpdateResultDto>.Failure(
                    Error.Validation("MARKS_OUT_OF_RANGE", $"Marks {item.MarksObtained.Value} out of range (0 to {examSubject.MaxMarks})."));
            }
        }

        foreach (var item in command.Entries)
        {
            if (existingEntries.TryGetValue(item.StudentId, out var entry))
            {
                // ACA-003: Optimistic concurrency base_version check
                if (item.BaseVersion != entry.Version)
                {
                    conflicts.Add(new MarksConflictItemDto(
                        item.StudentId,
                        entry.Version,
                        entry.MarksObtained,
                        entry.IsAbsent,
                        entry.IsExempt));
                    continue;
                }

                // Update entry
                entry.Update(item.MarksObtained, item.IsAbsent, item.IsExempt, item.Remarks, item.BaseVersion, userId);

                // Add version snapshot per ACA-005
                var versionSnapshot = MarkEntryVersion.Create(
                    tenantId.Value,
                    entry.Id,
                    sheet.Id,
                    item.StudentId,
                    entry.Version,
                    item.MarksObtained,
                    item.IsAbsent,
                    item.IsExempt,
                    userId,
                    userRole,
                    item.Remarks ?? "Bulk edit update");
                await _db.MarkEntryVersions.AddAsync(versionSnapshot, cancellationToken);
            }
            else
            {
                // New entry
                entry = MarkEntry.Create(
                    tenantId.Value,
                    sheet.Id,
                    item.StudentId,
                    item.MarksObtained,
                    item.IsAbsent,
                    item.IsExempt,
                    item.Remarks);

                sheet.AddEntry(entry);
                await _db.MarkEntries.AddAsync(entry, cancellationToken);

                var versionSnapshot = MarkEntryVersion.Create(
                    tenantId.Value,
                    entry.Id,
                    sheet.Id,
                    item.StudentId,
                    entry.Version,
                    item.MarksObtained,
                    item.IsAbsent,
                    item.IsExempt,
                    userId,
                    userRole,
                    item.Remarks ?? "Initial marks entry");
                await _db.MarkEntryVersions.AddAsync(versionSnapshot, cancellationToken);
            }
        }

        if (conflicts.Count > 0)
        {
            return Result<MarksBulkUpdateResultDto>.Success(new MarksBulkUpdateResultDto(true, [], conflicts));
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Map updated entries
        foreach (var entry in sheet.Entries)
        {
            var student = await _studentDirectory.GetStudentByIdAsync(tenantId.Value, entry.StudentId, cancellationToken);
            decimal pct = entry.MarksObtained.HasValue && examSubject.MaxMarks > 0
                ? (entry.MarksObtained.Value / examSubject.MaxMarks) * 100m
                : 0m;
            var (gradeLabel, gradePoint) = defaultScale.GetGrade(pct);

            updatedEntries.Add(new MarkEntryDto(
                entry.Id,
                entry.MarkSheetId,
                entry.StudentId,
                student?.AdmissionNumber ?? "ADM",
                student?.FullName ?? "Student",
                entry.MarksObtained,
                entry.IsAbsent,
                entry.IsExempt,
                entry.Remarks,
                entry.Version,
                gradeLabel,
                gradePoint));
        }

        return Result<MarksBulkUpdateResultDto>.Success(new MarksBulkUpdateResultDto(false, updatedEntries, []));
    }
}

public record SubmitMarkSheetCommand(Guid MarkSheetId) : ICommand<MarkSheetDto>;

public class SubmitMarkSheetCommandHandler : ICommandHandler<SubmitMarkSheetCommand, MarkSheetDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public SubmitMarkSheetCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext, ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<MarkSheetDto>> HandleAsync(SubmitMarkSheetCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var sheet = await _db.MarkSheets
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s => s.Id == command.MarkSheetId && s.TenantId == tenantId.Value, cancellationToken);

        if (sheet == null)
        {
            return Result<MarkSheetDto>.Failure(Error.NotFound("SHEET_NOT_FOUND", "Mark sheet not found."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        if (sheet.SubmittedByUserId.HasValue && sheet.SubmittedByUserId.Value == userId && userId != Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(
                Error.Forbidden("SELF_APPROVAL_FORBIDDEN", "The user who submitted a mark sheet cannot approve it."));
        }

        var now = DateTimeOffset.UtcNow;

        try
        {
            sheet.Submit(userId, now);
        }
        catch (InvalidOperationException ex)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("INVALID_TRANSITION", ex.Message));
        }

        await _db.SaveChangesAsync(cancellationToken);

        var dto = new MarkSheetDto(
            sheet.Id,
            sheet.ExamSubjectId,
            sheet.SectionId,
            sheet.Status.ToString(),
            sheet.Version,
            sheet.SubmittedByUserId,
            sheet.SubmittedAt,
            sheet.ApprovedByUserId,
            sheet.ApprovedAt,
            sheet.PublishedByUserId,
            sheet.PublishedAt,
            sheet.ReopenedByUserId,
            sheet.ReopenedAt,
            sheet.ReopenReason,
            100m,
            33m,
            []);

        return Result<MarkSheetDto>.Success(dto);
    }
}

public record ApproveMarkSheetCommand(Guid MarkSheetId) : ICommand<MarkSheetDto>;

public class ApproveMarkSheetCommandHandler : ICommandHandler<ApproveMarkSheetCommand, MarkSheetDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;

    public ApproveMarkSheetCommandHandler(IAcademicsDbContext db, ITenantContext tenantContext, ICurrentUser currentUser)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
    }

    public async Task<Result<MarkSheetDto>> HandleAsync(ApproveMarkSheetCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var sheet = await _db.MarkSheets
            .FirstOrDefaultAsync(s => s.Id == command.MarkSheetId && s.TenantId == tenantId.Value, cancellationToken);

        if (sheet == null)
        {
            return Result<MarkSheetDto>.Failure(Error.NotFound("SHEET_NOT_FOUND", "Mark sheet not found."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        if (sheet.SubmittedByUserId.HasValue && sheet.SubmittedByUserId.Value == userId && userId != Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(
                Error.Forbidden("SELF_APPROVAL_FORBIDDEN", "The user who submitted a mark sheet cannot approve it."));
        }

        var now = DateTimeOffset.UtcNow;

        try
        {
            sheet.Approve(userId, now);
        }
        catch (InvalidOperationException ex)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("INVALID_TRANSITION", ex.Message));
        }

        await _db.SaveChangesAsync(cancellationToken);

        var dto = new MarkSheetDto(
            sheet.Id,
            sheet.ExamSubjectId,
            sheet.SectionId,
            sheet.Status.ToString(),
            sheet.Version,
            sheet.SubmittedByUserId,
            sheet.SubmittedAt,
            sheet.ApprovedByUserId,
            sheet.ApprovedAt,
            sheet.PublishedByUserId,
            sheet.PublishedAt,
            sheet.ReopenedByUserId,
            sheet.ReopenedAt,
            sheet.ReopenReason,
            100m,
            33m,
            []);

        return Result<MarkSheetDto>.Success(dto);
    }
}

public record PublishMarkSheetCommand(Guid MarkSheetId) : ICommand<MarkSheetDto>;

public class PublishMarkSheetCommandHandler : ICommandHandler<PublishMarkSheetCommand, MarkSheetDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;

    public PublishMarkSheetCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
    }

    public async Task<Result<MarkSheetDto>> HandleAsync(PublishMarkSheetCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var sheet = await _db.MarkSheets
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s => s.Id == command.MarkSheetId && s.TenantId == tenantId.Value, cancellationToken);

        if (sheet == null)
        {
            return Result<MarkSheetDto>.Failure(Error.NotFound("SHEET_NOT_FOUND", "Mark sheet not found."));
        }

        var examSubject = await _db.ExamSubjects
            .FirstOrDefaultAsync(es => es.Id == sheet.ExamSubjectId && es.TenantId == tenantId.Value, cancellationToken);

        var userId = _currentUser.UserId ?? Guid.Empty;
        if (sheet.SubmittedByUserId.HasValue && sheet.SubmittedByUserId.Value == userId && userId != Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(
                Error.Forbidden("SELF_APPROVAL_FORBIDDEN", "The user who submitted a mark sheet cannot approve it."));
        }

        var now = DateTimeOffset.UtcNow;

        try
        {
            sheet.Publish(userId, now);
        }
        catch (InvalidOperationException ex)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("INVALID_TRANSITION", ex.Message));
        }

        // Emit MarksPublishedEvent in transactional outbox per ACA-009
        if (examSubject != null)
        {
            var pubEvent = new MarksPublishedEvent(
                tenantId.Value,
                examSubject.ExamId,
                sheet.SectionId,
                userId,
                now);
            await _outboxWriter.EnqueueAsync(pubEvent, tenantId.Value, "messaging", cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);

        var dto = new MarkSheetDto(
            sheet.Id,
            sheet.ExamSubjectId,
            sheet.SectionId,
            sheet.Status.ToString(),
            sheet.Version,
            sheet.SubmittedByUserId,
            sheet.SubmittedAt,
            sheet.ApprovedByUserId,
            sheet.ApprovedAt,
            sheet.PublishedByUserId,
            sheet.PublishedAt,
            sheet.ReopenedByUserId,
            sheet.ReopenedAt,
            sheet.ReopenReason,
            100m,
            33m,
            []);

        return Result<MarkSheetDto>.Success(dto);
    }
}

public record ReopenMarkSheetCommand(Guid MarkSheetId, string Reason) : ICommand<MarkSheetDto>;

public class ReopenMarkSheetCommandHandler : ICommandHandler<ReopenMarkSheetCommand, MarkSheetDto>
{
    private readonly IAcademicsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;

    public ReopenMarkSheetCommandHandler(
        IAcademicsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
    }

    public async Task<Result<MarkSheetDto>> HandleAsync(ReopenMarkSheetCommand command, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("TENANT_REQUIRED", "Tenant context missing."));
        }

        var userRole = _currentUser.Role ?? "Teacher";
        var isAdmin = string.Equals(userRole, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(userRole, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

        // ACA-005: Only Admin can reopen
        if (!isAdmin)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("UNAUTHORIZED", "Only a School Admin can reopen a mark sheet."));
        }

        // Reason required >= 5 chars
        if (string.IsNullOrWhiteSpace(command.Reason) || command.Reason.Trim().Length < 5)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("REASON_REQUIRED", "Reopening a mark sheet requires a mandatory reason of at least 5 characters."));
        }

        var sheet = await _db.MarkSheets
            .Include(s => s.Entries)
            .FirstOrDefaultAsync(s => s.Id == command.MarkSheetId && s.TenantId == tenantId.Value, cancellationToken);

        if (sheet == null)
        {
            return Result<MarkSheetDto>.Failure(Error.NotFound("SHEET_NOT_FOUND", "Mark sheet not found."));
        }

        var userId = _currentUser.UserId ?? Guid.Empty;
        if (sheet.SubmittedByUserId.HasValue && sheet.SubmittedByUserId.Value == userId && userId != Guid.Empty)
        {
            return Result<MarkSheetDto>.Failure(
                Error.Forbidden("SELF_APPROVAL_FORBIDDEN", "The user who submitted a mark sheet cannot approve it."));
        }

        var now = DateTimeOffset.UtcNow;

        try
        {
            sheet.Reopen(userId, command.Reason, now);
        }
        catch (Exception ex)
        {
            return Result<MarkSheetDto>.Failure(Error.Validation("INVALID_TRANSITION", ex.Message));
        }

        // ACA-005: Snapshot current entries into mark_entry_versions on reopen
        foreach (var entry in sheet.Entries)
        {
            var versionSnapshot = MarkEntryVersion.Create(
                tenantId.Value,
                entry.Id,
                sheet.Id,
                entry.StudentId,
                entry.Version,
                entry.MarksObtained,
                entry.IsAbsent,
                entry.IsExempt,
                userId,
                userRole,
                command.Reason.Trim());
            await _db.MarkEntryVersions.AddAsync(versionSnapshot, cancellationToken);
        }

        // Emits MarkSheetReopenedEvent
        var reopenedEvent = new MarkSheetReopenedEvent(
            tenantId.Value,
            sheet.Id,
            command.Reason,
            userId,
            now);
        await _outboxWriter.EnqueueAsync(reopenedEvent, tenantId.Value, "default", cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        var dto = new MarkSheetDto(
            sheet.Id,
            sheet.ExamSubjectId,
            sheet.SectionId,
            sheet.Status.ToString(),
            sheet.Version,
            sheet.SubmittedByUserId,
            sheet.SubmittedAt,
            sheet.ApprovedByUserId,
            sheet.ApprovedAt,
            sheet.PublishedByUserId,
            sheet.PublishedAt,
            sheet.ReopenedByUserId,
            sheet.ReopenedAt,
            sheet.ReopenReason,
            100m,
            33m,
            []);

        return Result<MarkSheetDto>.Success(dto);
    }
}
