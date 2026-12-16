using Microsoft.EntityFrameworkCore;
using School.Academics.Contracts;
using School.Academics.Contracts.DTOs;
using School.Attendance.Contracts;
using School.Attendance.Contracts.DTOs;
using School.Audit.Contracts;
using School.Audit.Contracts.DTOs;
using School.Dashboard.Application.Common;
using School.Dashboard.Infrastructure.Persistence;
using School.Identity.Contracts;
using School.Messaging.Contracts;
using School.Messaging.Contracts.DTOs;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;

namespace School.Dashboard.Tests;

public class TestTenantContext : ITenantContext
{
    public Guid? TenantId { get; set; }
    public string? SchoolCode { get; set; }
    public string? TimeZone { get; set; } = "Asia/Kolkata";
}

public class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; } = Guid.NewGuid();
    public string? Email { get; set; } = "admin@vidyalaya.local";
    public string? Role { get; set; } = "SchoolAdmin";
    public Guid? MembershipId { get; set; } = Guid.NewGuid();
    public Guid? DeviceId { get; set; } = Guid.NewGuid();
    public int? PermissionVersion { get; set; } = 1;
    public bool IsAuthenticated => true;
    public Guid? TenantId { get; set; }
}

public class MockAttendanceService : IAttendanceService
{
    public DailyAttendanceSummaryDto DailySummary { get; set; } = new(500, 480, 20, 96.0);
    public List<MissingAttendanceSectionDto> MissingSections { get; set; } = [];

    public Task<StudentAttendanceSummaryDto?> GetStudentAttendanceSummaryAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default) => Task.FromResult<StudentAttendanceSummaryDto?>(null);
    public Task<List<MissingAttendanceSectionDto>> GetMissingAttendanceSectionsAsync(Guid tenantId, DateOnly date, int? period = null, CancellationToken cancellationToken = default) => Task.FromResult(MissingSections);
    public Task<DailyAttendanceSummaryDto> GetDailyAttendanceSummaryAsync(Guid tenantId, DateOnly date, CancellationToken cancellationToken = default) => Task.FromResult(DailySummary);
    public Task<List<DailyAttendanceTrendPointDto>> GetAttendanceTrendAsync(Guid tenantId, DateOnly endDate, int days = 6, CancellationToken cancellationToken = default) => Task.FromResult(new List<DailyAttendanceTrendPointDto>());
    public Task<ClassAttendanceReportDto?> GetClassAttendanceReportAsync(Guid tenantId, Guid sectionId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default) => Task.FromResult<ClassAttendanceReportDto?>(null);
}

public class MockAcademicsService : IAcademicsService
{
    public PendingMarkSheetsDto PendingMarks { get; set; } = new(2, 1, 0);

    public Task<List<ReportCardSummaryDto>> GetStudentReportCardsAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default) => Task.FromResult(new List<ReportCardSummaryDto>());
    public Task<List<StudentSubjectResultDto>> GetStudentResultsTrendAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default) => Task.FromResult(new List<StudentSubjectResultDto>());
    public Task<ReportCardDetailDto?> GetReportCardDetailAsync(Guid tenantId, Guid reportCardId, CancellationToken cancellationToken = default) => Task.FromResult<ReportCardDetailDto?>(null);
    public Task<PendingMarkSheetsDto> GetPendingMarkSheetsSummaryAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult(PendingMarks);
}

public class MockMessagingService : IMessagingService
{
    public DailyDeliveryStatsDto DeliveryStats { get; set; } = new(480, 475, 5, 25);

    public Task<NotificationDto?> SendDirectAlertAsync(Guid tenantId, string recipientType, Guid recipientId, string title, string body, string templateKey, Dictionary<string, string> variables, bool isCritical = false, CancellationToken cancellationToken = default) => Task.FromResult<NotificationDto?>(null);
    public Task<NotificationDto?> SendSectionNotificationAsync(Guid tenantId, Guid sectionId, string title, string body, List<string>? attachments = null, string? targetRoute = null, CancellationToken cancellationToken = default) => Task.FromResult<NotificationDto?>(null);
    public Task<NotificationDto?> SendRoleNotificationAsync(Guid tenantId, string role, string title, string body, string type = "Announcement", string? targetRoute = null, Dictionary<string, string>? metadata = null, CancellationToken cancellationToken = default) => Task.FromResult<NotificationDto?>(null);
    public Task<NotificationDto?> SendTargetedNotificationAsync(Guid tenantId, string title, string body, string type, string priority, string audienceType, Guid? targetId = null, List<Guid>? specificRecipientIds = null, string? targetRoute = null, Dictionary<string, string>? metadata = null, CancellationToken cancellationToken = default) => Task.FromResult<NotificationDto?>(null);
    public Task<List<InboxItemDto>> GetInboxAsync(Guid tenantId, Guid userId, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default) => Task.FromResult(new List<InboxItemDto>());
    public Task<NotificationStatsDto?> GetNotificationStatsAsync(Guid tenantId, Guid notificationId, CancellationToken cancellationToken = default) => Task.FromResult<NotificationStatsDto?>(null);
    public Task<DailyDeliveryStatsDto> GetDailyDeliveryStatsAsync(Guid tenantId, DateOnly date, CancellationToken cancellationToken = default) => Task.FromResult(DeliveryStats);
    public Task<bool> AcknowledgeDeliveryAsync(Guid tenantId, Guid deliveryId, DateTimeOffset timestamp, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task<bool> RecordMessageReadAsync(Guid tenantId, Guid deliveryId, DateTimeOffset timestamp, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task<bool> SubmitActionResponseAsync(Guid tenantId, Guid deliveryId, string response, CancellationToken cancellationToken = default) => Task.FromResult(true);
}

public class MockStudentDirectory : IStudentDirectory
{
    public int ActiveStudentCount { get; set; } = 500;
    public int ActiveStaffCount { get; set; } = 32;
    public Dictionary<Guid, int> StudentCountsByTenant { get; set; } = new();

    public Task<StudentSummaryDto?> GetStudentByIdAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default) => Task.FromResult<StudentSummaryDto?>(null);
    public Task<List<StudentSummaryDto>> GetStudentsBySectionAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default) => Task.FromResult(new List<StudentSummaryDto>());
    public Task<int> GetActiveStudentCountAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult(ActiveStudentCount);
    public Task<Dictionary<Guid, int>> GetActiveStudentCountsByTenantAsync(CancellationToken cancellationToken = default) => Task.FromResult(StudentCountsByTenant);
    public Task<int> GetActiveStaffCountAsync(Guid tenantId, CancellationToken cancellationToken = default) => Task.FromResult(ActiveStaffCount);
}

public class MockTenantService : ITenantService
{
    public List<SchoolDto> Schools { get; set; } = [];

    public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var school = Schools.FirstOrDefault(s => s.Id == tenantId);
        return Task.FromResult(school != null && school.Status == "Active");
    }

    public Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Schools.FirstOrDefault(s => s.Id == tenantId));
    }

    public Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Schools.ToList());
    }

    public Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, CancellationToken cancellationToken = default)
    {
        var index = Schools.FindIndex(s => s.Id == schoolId);
        if (index < 0) return Task.FromResult(false);

        var cur = Schools[index];
        Schools[index] = cur with
        {
            MaxStudents = maxStudents ?? cur.MaxStudents
        };
        return Task.FromResult(true);
    }

    public Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken cancellationToken = default)
    {
        var index = Schools.FindIndex(s => s.Id == schoolId);
        if (index < 0) return Task.FromResult(false);

        var cur = Schools[index];
        Schools[index] = cur with { Status = "Suspended", SuspensionReason = reason };
        return Task.FromResult(true);
    }

    public List<SchoolPaymentDto> Payments { get; } = [];

    public Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken cancellationToken = default)
    {
        var index = Schools.FindIndex(s => s.Id == schoolId);
        if (index < 0) return Task.FromResult(false);

        var cur = Schools[index];
        Schools[index] = cur with { Status = "Active", SuspensionReason = null };
        return Task.FromResult(true);
    }

    public Task<bool> UpdateSchoolBillingAsync(
        Guid schoolId,
        string paymentMode,
        string paymentStatus,
        string subscriptionPlan,
        string billingCycle,
        decimal subscriptionAmount,
        DateOnly? lastPaymentDate,
        DateOnly? nextDueDate,
        string? paymentReference,
        string? billingNotes,
        CancellationToken cancellationToken = default)
    {
        var index = Schools.FindIndex(s => s.Id == schoolId);
        if (index < 0) return Task.FromResult(false);

        var cur = Schools[index];
        Schools[index] = cur with
        {
            PaymentMode = paymentMode,
            PaymentStatus = paymentStatus,
            SubscriptionPlan = subscriptionPlan,
            BillingCycle = billingCycle,
            SubscriptionAmount = subscriptionAmount,
            LastPaymentDate = lastPaymentDate,
            NextDueDate = nextDueDate,
            PaymentReference = paymentReference,
            BillingNotes = billingNotes,
        };
        return Task.FromResult(true);
    }

    public Task<SchoolPaymentDto?> RecordSchoolPaymentAsync(
        Guid schoolId,
        decimal amount,
        string paymentMode,
        string paymentStatus,
        DateOnly paidOn,
        string? periodLabel,
        string? referenceNumber,
        string? notes,
        Guid? recordedByUserId,
        DateOnly? nextDueDate = null,
        CancellationToken cancellationToken = default)
    {
        var index = Schools.FindIndex(s => s.Id == schoolId);
        if (index < 0) return Task.FromResult<SchoolPaymentDto?>(null);

        var payment = new SchoolPaymentDto(
            Guid.CreateVersion7(),
            schoolId,
            amount,
            paymentMode,
            paymentStatus,
            paidOn,
            periodLabel,
            referenceNumber,
            notes,
            recordedByUserId,
            DateTimeOffset.UtcNow);
        Payments.Add(payment);

        var cur = Schools[index];
        Schools[index] = cur with
        {
            PaymentMode = paymentMode,
            PaymentStatus = paymentStatus,
            LastPaymentDate = paidOn,
            NextDueDate = nextDueDate ?? cur.NextDueDate,
            PaymentReference = referenceNumber ?? cur.PaymentReference,
        };
        return Task.FromResult<SchoolPaymentDto?>(payment);
    }

    public Task<List<SchoolPaymentDto>> GetSchoolPaymentsAsync(Guid schoolId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Payments.Where(p => p.SchoolId == schoolId).ToList());
    }
}

public class MockAuditWriter : IAuditWriter
{
    public List<CreateAuditEntryDto> RecordedEntries { get; } = [];

    public Task WriteAsync(CreateAuditEntryDto entry, CancellationToken cancellationToken = default)
    {
        RecordedEntries.Add(entry);
        return Task.CompletedTask;
    }

    public Task<List<AuditLogDto>> QueryLogsAsync(Guid tenantId, AuditLogFilterDto filter, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(RecordedEntries.Select(e => new AuditLogDto(
            Guid.NewGuid(),
            e.ActorUserId,
            e.ActorRole,
            e.Action,
            e.EntityName,
            e.EntityId,
            e.BeforeStateJson,
            e.AfterStateJson,
            e.IpAddress,
            e.CorrelationId,
            DateTimeOffset.UtcNow)).ToList());
    }
}

public static class TestFixtures
{
    public static DashboardDbContext CreateDashboardDbContext(Guid tenantId, string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<DashboardDbContext>()
            .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
            .Options;

        var tenantContext = new TestTenantContext { TenantId = tenantId };
        return new DashboardDbContext(options, tenantContext);
    }
}
