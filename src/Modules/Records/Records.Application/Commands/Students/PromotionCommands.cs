using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Academics.Contracts;
using School.Fees.Contracts;
using School.Identity.Contracts;
using School.Records.Application.Common;
using School.Records.Contracts;
using School.Records.Domain.Entities;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Records.Application.Commands.Students;

public record PromotionDecisionDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    string AdmissionNumber,
    decimal AnnualPercentage,
    decimal AttendancePercentage,
    int MeritRank,
    decimal PendingFeeDues,
    string Outcome,
    Guid? TargetClassRoomId,
    Guid? TargetSectionId,
    string? NewRollNumber,
    string? Remarks);

public record PromotionBatchDto(
    Guid Id,
    Guid SourceAcademicYearId,
    Guid TargetAcademicYearId,
    Guid SourceSectionId,
    string RollNumberStrategy,
    string Status,
    DateTimeOffset? ExecutedAt,
    List<PromotionDecisionDto> Decisions);

public record PromotionExecutionResultDto(
    Guid BatchId,
    int PromotedCount,
    int DetainedCount,
    int GraduatedCount,
    int TransferredOutCount);

public record PreviewSectionPromotionCommand(
    Guid SourceAcademicYearId,
    Guid TargetAcademicYearId,
    Guid SourceSectionId,
    Guid? DefaultTargetClassRoomId,
    Guid? DefaultTargetSectionId,
    string RollNumberStrategy = "MeritOrder") : ICommand<PromotionBatchDto>;

public class PreviewSectionPromotionCommandHandler : ICommandHandler<PreviewSectionPromotionCommand, PromotionBatchDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ISessionAcademicsService _academicsService;
    private readonly IFeeDuesService _feeDuesService;

    public PreviewSectionPromotionCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        ISessionAcademicsService academicsService,
        IFeeDuesService feeDuesService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _academicsService = academicsService;
        _feeDuesService = feeDuesService;
    }

    public async Task<Result<PromotionBatchDto>> HandleAsync(
        PreviewSectionPromotionCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<PromotionBatchDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        if (command.SourceAcademicYearId == command.TargetAcademicYearId)
        {
            return Result<PromotionBatchDto>.Failure(Error.Validation("SAME_YEAR", "Source and target academic years must be different."));
        }

        if (!Enum.TryParse<RollNumberStrategy>(command.RollNumberStrategy, true, out var strategy))
        {
            strategy = RollNumberStrategy.MeritOrder;
        }

        var tenantId = _tenantContext.TenantId.Value;

        var existing = await _db.PromotionBatches
            .Include(b => b.Decisions)
            .FirstOrDefaultAsync(b => b.TenantId == tenantId &&
                                      b.SourceAcademicYearId == command.SourceAcademicYearId &&
                                      b.TargetAcademicYearId == command.TargetAcademicYearId &&
                                      b.SourceSectionId == command.SourceSectionId, cancellationToken);

        if (existing is not null && existing.Status == PromotionBatchStatus.Executed)
        {
            return Result<PromotionBatchDto>.Success(MapBatch(existing));
        }

        var students = await _db.Students
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.IsActive && s.DeletedAt == null && s.CurrentSectionId == command.SourceSectionId)
            .ToListAsync(cancellationToken);

        var annualSummaries = (await _academicsService.GetSectionAnnualSummariesAsync(
                tenantId, command.SourceAcademicYearId, command.SourceSectionId, cancellationToken))
            .ToDictionary(x => x.StudentId);

        if (students.Any(student =>
                !annualSummaries.TryGetValue(student.Id, out var summary) ||
                string.Equals(summary.SuggestedOutcome, "Incomplete", StringComparison.OrdinalIgnoreCase)))
        {
            return Result<PromotionBatchDto>.Failure(Error.Conflict(
                "ACADEMIC_RESULTS_INCOMPLETE",
                "Promotion recommendations require published marks for every student and exam subject in the selected section."));
        }

        var feeDues = await _feeDuesService.GetPendingDuesByStudentIdsAsync(
            tenantId, students.Select(s => s.Id), cancellationToken);

        if (existing is not null)
        {
            _db.PromotionDecisions.RemoveRange(existing.Decisions);
            existing.Decisions.Clear();
            existing.UpdateStrategy(strategy);
        }
        else
        {
            existing = PromotionBatch.CreateDraft(
                tenantId,
                command.SourceAcademicYearId,
                command.TargetAcademicYearId,
                command.SourceSectionId,
                strategy,
                _currentUser.UserId);
            _db.PromotionBatches.Add(existing);
        }

        var enriched = students.Select(s =>
        {
            var sum = annualSummaries[s.Id];
            feeDues.TryGetValue(s.Id, out var dues);
            var pct = sum.AnnualPercentage;
            var att = sum.AttendancePercentage;
            var rank = sum.Rank;
            var suggested = sum.SuggestedOutcome == "Detain" ? PromotionOutcome.Detain : PromotionOutcome.Promote;
            if (suggested == PromotionOutcome.Promote && (!command.DefaultTargetClassRoomId.HasValue || !command.DefaultTargetSectionId.HasValue))
            {
                // If no next class is passed, default to Graduate (outgoing class)
                suggested = PromotionOutcome.Graduate;
            }
            return new
            {
                Student = s,
                Pct = pct,
                Att = att,
                Rank = rank,
                Dues = dues?.PendingAmount ?? 0m,
                Outcome = suggested
            };
        }).ToList();

        var ordered = strategy switch
        {
            RollNumberStrategy.Alphabetical => enriched.OrderBy(x => x.Student.FullName, StringComparer.OrdinalIgnoreCase).ToList(),
            RollNumberStrategy.KeepExisting => enriched.OrderBy(x => x.Student.RollNumber ?? "9999", StringComparer.OrdinalIgnoreCase).ToList(),
            _ => enriched.OrderByDescending(x => x.Pct).ThenBy(x => x.Student.FullName, StringComparer.OrdinalIgnoreCase).ToList()
        };

        int nextRoll = 1;
        var decisions = new List<PromotionDecision>();
        foreach (var item in ordered)
        {
            var isPromote = item.Outcome == PromotionOutcome.Promote;
            var targetClass = isPromote ? command.DefaultTargetClassRoomId : (item.Outcome == PromotionOutcome.Detain ? item.Student.CurrentClassRoomId : null);
            var targetSec = isPromote ? command.DefaultTargetSectionId : (item.Outcome == PromotionOutcome.Detain ? item.Student.CurrentSectionId : null);
            string? roll = strategy == RollNumberStrategy.KeepExisting
                ? item.Student.RollNumber
                : (item.Outcome is PromotionOutcome.Promote or PromotionOutcome.Detain ? nextRoll++.ToString("D2") : null);

            var decision = PromotionDecision.Create(
                tenantId,
                existing.Id,
                item.Student.Id,
                item.Student.FullName,
                item.Student.AdmissionNumber,
                item.Pct,
                item.Att,
                item.Rank,
                item.Dues,
                item.Outcome,
                targetClass,
                targetSec,
                roll);

            decisions.Add(decision);
            _db.PromotionDecisions.Add(decision);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<PromotionBatchDto>.Success(MapBatch(existing, decisions));
    }

    internal static PromotionBatchDto MapBatch(PromotionBatch b, List<PromotionDecision>? overrideDecisions = null)
    {
        var list = (overrideDecisions ?? b.Decisions.ToList())
            .OrderBy(d => d.NewRollNumber ?? "ZZZZ")
            .ThenBy(d => d.StudentName)
            .Select(d => new PromotionDecisionDto(
                d.Id, d.StudentId, d.StudentName, d.AdmissionNumber,
                d.AnnualPercentage, d.AttendancePercentage, d.MeritRank, d.PendingFeeDues,
                d.Outcome.ToString(), d.TargetClassRoomId, d.TargetSectionId,
                d.NewRollNumber, d.Remarks))
            .ToList();

        return new PromotionBatchDto(
            b.Id, b.SourceAcademicYearId, b.TargetAcademicYearId, b.SourceSectionId,
            b.RollNumberStrategy.ToString(), b.Status.ToString(), b.ExecutedAt, list);
    }
}

public record UpdatePromotionDecisionItem(
    Guid DecisionId,
    string Outcome,
    Guid? TargetClassRoomId,
    Guid? TargetSectionId,
    string? NewRollNumber,
    string? Remarks);

public record UpdatePromotionBatchDecisionsCommand(
    Guid BatchId,
    List<UpdatePromotionDecisionItem> Decisions) : ICommand<PromotionBatchDto>;

public class UpdatePromotionBatchDecisionsCommandHandler : ICommandHandler<UpdatePromotionBatchDecisionsCommand, PromotionBatchDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public UpdatePromotionBatchDecisionsCommandHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<PromotionBatchDto>> HandleAsync(
        UpdatePromotionBatchDecisionsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<PromotionBatchDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var batch = await _db.PromotionBatches
            .Include(b => b.Decisions)
            .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Id == command.BatchId, cancellationToken);

        if (batch is null)
        {
            return Result<PromotionBatchDto>.Failure(Error.NotFound("BATCH_NOT_FOUND", "Promotion batch not found."));
        }

        if (batch.Status == PromotionBatchStatus.Executed)
        {
            return Result<PromotionBatchDto>.Failure(Error.Conflict("BATCH_EXECUTED", "Cannot edit an already executed promotion batch."));
        }

        var map = batch.Decisions.ToDictionary(d => d.Id);
        foreach (var item in command.Decisions)
        {
            if (map.TryGetValue(item.DecisionId, out var decision) &&
                Enum.TryParse<PromotionOutcome>(item.Outcome, true, out var outcome))
            {
                decision.UpdateDecision(outcome, item.TargetClassRoomId, item.TargetSectionId, item.NewRollNumber, item.Remarks);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<PromotionBatchDto>.Success(PreviewSectionPromotionCommandHandler.MapBatch(batch));
    }
}

public record ExecutePromotionBatchCommand(Guid BatchId, bool BlockOnPendingFeeDues = false) : ICommand<PromotionExecutionResultDto>;

public class ExecutePromotionBatchCommandHandler : ICommandHandler<ExecutePromotionBatchCommand, PromotionExecutionResultDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly IOutboxWriter _outboxWriter;
    private readonly ILogger<ExecutePromotionBatchCommandHandler> _logger;

    public ExecutePromotionBatchCommandHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ICurrentUser currentUser,
        IOutboxWriter outboxWriter,
        ILogger<ExecutePromotionBatchCommandHandler> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _outboxWriter = outboxWriter;
        _logger = logger;
    }

    public async Task<Result<PromotionExecutionResultDto>> HandleAsync(
        ExecutePromotionBatchCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<PromotionExecutionResultDto>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var batch = await _db.PromotionBatches
            .Include(b => b.Decisions)
            .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Id == command.BatchId, cancellationToken);

        if (batch is null)
        {
            return Result<PromotionExecutionResultDto>.Failure(Error.NotFound("BATCH_NOT_FOUND", "Promotion batch not found."));
        }

        if (batch.Status == PromotionBatchStatus.Executed)
        {
            return Result<PromotionExecutionResultDto>.Failure(Error.Conflict("ALREADY_EXECUTED", "Promotion batch is already executed."));
        }

        if (command.BlockOnPendingFeeDues && batch.Decisions.Any(d => d.PendingFeeDues > 0))
        {
            return Result<PromotionExecutionResultDto>.Failure(
                Error.Validation("PENDING_FEE_DUES", "Some students in this batch have unpaid fee dues from the current session."));
        }

        var studentIds = batch.Decisions.Select(d => d.StudentId).ToList();
        var students = await _db.Students
            .Where(s => s.TenantId == tenantId && studentIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        var oldEnrollments = await _db.StudentEnrollments
            .Where(e => e.TenantId == tenantId && e.AcademicYearId == batch.SourceAcademicYearId && studentIds.Contains(e.StudentId) && e.Status == "Active")
            .ToListAsync(cancellationToken);

        var enrollmentsByStudent = oldEnrollments.GroupBy(e => e.StudentId).ToDictionary(g => g.Key, g => g.ToList());
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        int promoted = 0, detained = 0, graduated = 0, transferred = 0;

        foreach (var d in batch.Decisions)
        {
            if (!students.TryGetValue(d.StudentId, out var student))
            {
                continue;
            }

            if (enrollmentsByStudent.TryGetValue(d.StudentId, out var activeEnrollments))
            {
                var finalStatus = d.Outcome switch
                {
                    PromotionOutcome.Promote => "Promoted",
                    PromotionOutcome.Detain => "Detained",
                    PromotionOutcome.Graduate => "Completed",
                    _ => "Transferred"
                };

                foreach (var enr in activeEnrollments)
                {
                    enr.EndEnrollment(finalStatus, today);
                }
            }

            if (d.Outcome is PromotionOutcome.Promote or PromotionOutcome.Detain)
            {
                var nextClass = d.TargetClassRoomId ?? student.CurrentClassRoomId;
                var nextSection = d.TargetSectionId ?? student.CurrentSectionId;
                student.AssignSection(nextClass, nextSection, d.NewRollNumber);

                _db.StudentEnrollments.Add(new StudentEnrollment
                {
                    TenantId = tenantId,
                    StudentId = student.Id,
                    AcademicYearId = batch.TargetAcademicYearId,
                    ClassRoomId = nextClass,
                    SectionId = nextSection,
                    RollNumber = d.NewRollNumber,
                    StartDate = today,
                    Status = "Active"
                });

                if (d.Outcome == PromotionOutcome.Promote) promoted++; else detained++;
            }
            else
            {
                student.SoftDelete();
                if (d.Outcome == PromotionOutcome.Graduate) graduated++; else transferred++;
            }
        }

        batch.MarkExecuted(_currentUser.UserId ?? Guid.Empty);
        await _outboxWriter.EnqueueAsync(
            new SessionPromotionExecutedEvent(batch.Id, batch.SourceAcademicYearId, batch.TargetAcademicYearId, promoted, detained, graduated, transferred),
            tenantId,
            cancellationToken: cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Executed promotion batch {BatchId}: Promoted={Promoted}, Detained={Detained}, Graduated={Graduated}, Transferred={Transferred}",
            batch.Id, promoted, detained, graduated, transferred);

        return Result<PromotionExecutionResultDto>.Success(new PromotionExecutionResultDto(batch.Id, promoted, detained, graduated, transferred));
    }
}

public record SessionPromotionExecutedEvent(
    Guid BatchId,
    Guid SourceAcademicYearId,
    Guid TargetAcademicYearId,
    int PromotedCount,
    int DetainedCount,
    int GraduatedCount,
    int TransferredOutCount);

public record GenerateTransferCertificateQuery(
    Guid StudentId,
    string? ClassName = null,
    string Reason = "Course Completed",
    string Language = "en",
    string? CertificateNumber = null) : IQuery<byte[]>;

public class GenerateTransferCertificateQueryHandler : IQueryHandler<GenerateTransferCertificateQuery, byte[]>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantService _tenantService;
    private readonly ITransferCertificatePdfGenerator _pdfGenerator;
    private readonly ISchoolSignatureService? _signatureService;
    private readonly IStaffSignatureService? _staffSignatureService;

    public GenerateTransferCertificateQueryHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ITenantService tenantService,
        ITransferCertificatePdfGenerator pdfGenerator,
        ISchoolSignatureService? signatureService = null,
        IStaffSignatureService? staffSignatureService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _tenantService = tenantService;
        _pdfGenerator = pdfGenerator;
        _signatureService = signatureService;
        _staffSignatureService = staffSignatureService;
    }

    public async Task<Result<byte[]>> HandleAsync(
        GenerateTransferCertificateQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<byte[]>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var student = await _db.Students
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == query.StudentId, cancellationToken);

        if (student is null)
        {
            return Result<byte[]>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(tenantId, cancellationToken);
        var className = string.IsNullOrWhiteSpace(query.ClassName) ? "Enrolled Class" : query.ClassName.Trim();

        var schoolSigs = _signatureService is not null
            ? await _signatureService.GetSignatureBytesAsync(tenantId, cancellationToken)
            : null;
        var teacherSig = (_staffSignatureService is not null && student.CurrentSectionId != Guid.Empty)
            ? await _staffSignatureService.GetClassTeacherSignatureAsync(tenantId, student.CurrentSectionId, cancellationToken)
            : null;
        var pdfSigs = (schoolSigs is null && teacherSig is null)
            ? null
            : new PdfSignatureAssets(
                ClassTeacherSignature: teacherSig?.SignatureBytes,
                ClassTeacherName: teacherSig?.FullName,
                PrincipalSignature: schoolSigs?.PrincipalSignature,
                PrincipalName: schoolSigs?.PrincipalName,
                SchoolSeal: schoolSigs?.SchoolSeal);

        var bytes = _pdfGenerator.GenerateTransferCertificatePdf(
            school?.Name ?? "Vidyalaya School",
            student.FullName,
            student.AdmissionNumber,
            student.DateOfBirth,
            className,
            query.Reason,
            DateOnly.FromDateTime(DateTime.UtcNow),
            query.Language,
            pdfSigs,
            query.CertificateNumber);

        return Result<byte[]>.Success(bytes);
    }
}

public record GenerateBonafideCertificateQuery(
    Guid StudentId,
    string? ClassName = null,
    string AcademicYear = "2026-27",
    string Purpose = "General Verification",
    string Language = "en",
    string? CertificateNumber = null) : IQuery<byte[]>;

public class GenerateBonafideCertificateQueryHandler : IQueryHandler<GenerateBonafideCertificateQuery, byte[]>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ITenantService _tenantService;
    private readonly ITransferCertificatePdfGenerator _pdfGenerator;
    private readonly ISchoolSignatureService? _signatureService;
    private readonly IStaffSignatureService? _staffSignatureService;

    public GenerateBonafideCertificateQueryHandler(
        IRecordsDbContext db,
        ITenantContext tenantContext,
        ITenantService tenantService,
        ITransferCertificatePdfGenerator pdfGenerator,
        ISchoolSignatureService? signatureService = null,
        IStaffSignatureService? staffSignatureService = null)
    {
        _db = db;
        _tenantContext = tenantContext;
        _tenantService = tenantService;
        _pdfGenerator = pdfGenerator;
        _signatureService = signatureService;
        _staffSignatureService = staffSignatureService;
    }

    public async Task<Result<byte[]>> HandleAsync(
        GenerateBonafideCertificateQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_tenantContext.TenantId.HasValue)
        {
            return Result<byte[]>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var student = await _db.Students
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.GuardianLinks)
            .ThenInclude(l => l.Guardian)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == query.StudentId, cancellationToken);

        if (student is null)
        {
            return Result<byte[]>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        var guardianName = student.GuardianLinks
            .OrderByDescending(l => l.IsPrimaryContact)
            .Select(l => l.Guardian?.FullName)
            .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? "Parent / Guardian";

        var school = await _tenantService.GetSchoolByIdAsync(tenantId, cancellationToken);
        var className = string.IsNullOrWhiteSpace(query.ClassName) ? "Enrolled Class" : query.ClassName.Trim();

        var schoolSigs = _signatureService is not null
            ? await _signatureService.GetSignatureBytesAsync(tenantId, cancellationToken)
            : null;
        var teacherSig = (_staffSignatureService is not null && student.CurrentSectionId != Guid.Empty)
            ? await _staffSignatureService.GetClassTeacherSignatureAsync(tenantId, student.CurrentSectionId, cancellationToken)
            : null;
        var pdfSigs = (schoolSigs is null && teacherSig is null)
            ? null
            : new PdfSignatureAssets(
                ClassTeacherSignature: teacherSig?.SignatureBytes,
                ClassTeacherName: teacherSig?.FullName,
                PrincipalSignature: schoolSigs?.PrincipalSignature,
                PrincipalName: schoolSigs?.PrincipalName,
                SchoolSeal: schoolSigs?.SchoolSeal);

        var bytes = _pdfGenerator.GenerateBonafideCertificatePdf(
            school?.Name ?? "Vidyalaya School",
            student.FullName,
            guardianName,
            student.AdmissionNumber,
            student.DateOfBirth,
            className,
            string.IsNullOrWhiteSpace(query.AcademicYear) ? "2026-27" : query.AcademicYear.Trim(),
            string.IsNullOrWhiteSpace(query.Purpose) ? "General Verification" : query.Purpose.Trim(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            query.Language,
            pdfSigs,
            query.CertificateNumber);

        return Result<byte[]>.Success(bytes);
    }
}
