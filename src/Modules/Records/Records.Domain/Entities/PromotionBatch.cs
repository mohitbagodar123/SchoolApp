using School.SharedKernel.Primitives;

namespace School.Records.Domain.Entities;

public enum PromotionBatchStatus
{
    Draft = 1,
    Executed = 2
}

public enum PromotionOutcome
{
    Promote = 1,
    Detain = 2,
    Graduate = 3,
    TransferOut = 4
}

public enum RollNumberStrategy
{
    MeritOrder = 1,
    Alphabetical = 2,
    KeepExisting = 3
}

public class PromotionBatch : TenantEntity
{
    protected PromotionBatch() { }

    public Guid SourceAcademicYearId { get; private set; }
    public Guid TargetAcademicYearId { get; private set; }
    public Guid SourceSectionId { get; private set; }
    public RollNumberStrategy RollNumberStrategy { get; private set; } = RollNumberStrategy.MeritOrder;
    public PromotionBatchStatus Status { get; private set; } = PromotionBatchStatus.Draft;
    public Guid? ExecutedByUserId { get; private set; }
    public DateTimeOffset? ExecutedAt { get; private set; }

    public ICollection<PromotionDecision> Decisions { get; private set; } = new List<PromotionDecision>();

    public static PromotionBatch CreateDraft(
        Guid tenantId,
        Guid sourceAcademicYearId,
        Guid targetAcademicYearId,
        Guid sourceSectionId,
        RollNumberStrategy rollNumberStrategy,
        Guid? createdBy = null)
    {
        var now = DateTimeOffset.UtcNow;
        return new PromotionBatch
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            SourceAcademicYearId = sourceAcademicYearId,
            TargetAcademicYearId = targetAcademicYearId,
            SourceSectionId = sourceSectionId,
            RollNumberStrategy = rollNumberStrategy,
            Status = PromotionBatchStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };
    }

    public void UpdateStrategy(RollNumberStrategy strategy)
    {
        RollNumberStrategy = strategy;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkExecuted(Guid executedByUserId)
    {
        if (Status == PromotionBatchStatus.Executed)
        {
            throw new InvalidOperationException("Promotion batch is already executed.");
        }

        Status = PromotionBatchStatus.Executed;
        ExecutedByUserId = executedByUserId;
        ExecutedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public class PromotionDecision : TenantEntity
{
    protected PromotionDecision() { }

    public Guid BatchId { get; private set; }
    public Guid StudentId { get; private set; }
    public string StudentName { get; private set; } = string.Empty;
    public string AdmissionNumber { get; private set; } = string.Empty;
    public decimal AnnualPercentage { get; private set; }
    public decimal AttendancePercentage { get; private set; }
    public int MeritRank { get; private set; }
    public decimal PendingFeeDues { get; private set; }
    public PromotionOutcome Outcome { get; private set; } = PromotionOutcome.Promote;
    public Guid? TargetClassRoomId { get; private set; }
    public Guid? TargetSectionId { get; private set; }
    public string? NewRollNumber { get; private set; }
    public string? Remarks { get; private set; }

    public PromotionBatch? Batch { get; private set; }

    public static PromotionDecision Create(
        Guid tenantId,
        Guid batchId,
        Guid studentId,
        string studentName,
        string admissionNumber,
        decimal annualPercentage,
        decimal attendancePercentage,
        int meritRank,
        decimal pendingFeeDues,
        PromotionOutcome outcome,
        Guid? targetClassRoomId,
        Guid? targetSectionId,
        string? newRollNumber,
        string? remarks = null)
    {
        var now = DateTimeOffset.UtcNow;
        return new PromotionDecision
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            BatchId = batchId,
            StudentId = studentId,
            StudentName = studentName,
            AdmissionNumber = admissionNumber,
            AnnualPercentage = annualPercentage,
            AttendancePercentage = attendancePercentage,
            MeritRank = meritRank,
            PendingFeeDues = pendingFeeDues,
            Outcome = outcome,
            TargetClassRoomId = targetClassRoomId,
            TargetSectionId = targetSectionId,
            NewRollNumber = string.IsNullOrWhiteSpace(newRollNumber) ? null : newRollNumber.Trim(),
            Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void UpdateDecision(
        PromotionOutcome outcome,
        Guid? targetClassRoomId,
        Guid? targetSectionId,
        string? newRollNumber,
        string? remarks)
    {
        Outcome = outcome;
        TargetClassRoomId = targetClassRoomId;
        TargetSectionId = targetSectionId;
        NewRollNumber = string.IsNullOrWhiteSpace(newRollNumber) ? null : newRollNumber.Trim();
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
