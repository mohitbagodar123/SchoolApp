using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Domain.Entities;
using School.Messaging.Domain.Enums;
using School.Records.Contracts;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;
using School.Tenancy.Contracts;

namespace School.Messaging.Application.Commands;

public record ProcessAbsenceAlertCommand(
    Guid TenantId,
    Guid StudentId,
    DateOnly Date,
    int? Period = null,
    string? Remarks = null) : ICommand<bool>;

public class ProcessAbsenceAlertCommandHandler : ICommandHandler<ProcessAbsenceAlertCommand, bool>
{
    private readonly IMessagingDbContext _db;
    private readonly IStudentDirectory _studentDirectory;
    private readonly IGuardianLinks _guardianLinks;
    private readonly IDeviceTokenRegistry _deviceTokenRegistry;
    private readonly ITenantService _tenantService;
    private readonly ITemplateRenderer _templateRenderer;
    private readonly ILogger<ProcessAbsenceAlertCommandHandler> _logger;

    public ProcessAbsenceAlertCommandHandler(
        IMessagingDbContext db,
        IStudentDirectory studentDirectory,
        IGuardianLinks guardianLinks,
        IDeviceTokenRegistry deviceTokenRegistry,
        ITenantService tenantService,
        ITemplateRenderer templateRenderer,
        ILogger<ProcessAbsenceAlertCommandHandler> logger)
    {
        _db = db;
        _studentDirectory = studentDirectory;
        _guardianLinks = guardianLinks;
        _deviceTokenRegistry = deviceTokenRegistry;
        _tenantService = tenantService;
        _templateRenderer = templateRenderer;
        _logger = logger;
    }

    public async Task<Result<bool>> HandleAsync(ProcessAbsenceAlertCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var periodLabel = command.Period.HasValue ? command.Period.Value.ToString() : "day";
        var baseDedupeKey = $"att:{command.StudentId}:{command.Date:yyyy-MM-dd}:{periodLabel}";

        // ATT-013: Deduplicate absence alerts per (student, date, period)
        var existing = await _db.Deliveries.AnyAsync(
            d => d.TenantId == command.TenantId && d.DedupeKey.StartsWith(baseDedupeKey),
            cancellationToken);

        if (existing)
        {
            _logger.LogInformation("Absence alert already dispatched for dedupe key {DedupeKey}. Skipping.", baseDedupeKey);
            return Result<bool>.Success(true);
        }

        var student = await _studentDirectory.GetStudentByIdAsync(command.TenantId, command.StudentId, cancellationToken);
        if (student == null)
        {
            _logger.LogWarning("Student {StudentId} not found for absence alert.", command.StudentId);
            return Result<bool>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        var school = await _tenantService.GetSchoolByIdAsync(command.TenantId, cancellationToken);
        var schoolName = school?.Name ?? "School";

        var template = await _db.MessageTemplates.FirstOrDefaultAsync(
            t => t.TenantId == command.TenantId && t.TemplateKey == "absence_alert",
            cancellationToken) ?? MessageTemplate.CreateStandardDltTemplates(command.TenantId).First(t => t.TemplateKey == "absence_alert");

        var variables = new Dictionary<string, string>
        {
            ["student_name"] = student.FullName,
            ["date"] = command.Date.ToString("dd-MMM-yyyy"),
            ["school_name"] = schoolName
        };

        var title = "Absence Alert";
        var body = _templateRenderer.Render(template.ContentPattern, variables);

        var notification = Notification.Create(
            command.TenantId,
            Guid.Empty,
            "System",
            NotificationType.AbsenceAlert,
            NotificationPriority.Critical,
            title,
            body,
            AudienceType.Student,
            command.StudentId);

        await _db.Notifications.AddAsync(notification, cancellationToken);

        // Fetch student guardians
        var guardians = await _guardianLinks.GetGuardiansForStudentAsync(command.TenantId, command.StudentId, cancellationToken);

        if (guardians.Count == 0)
        {
            _logger.LogWarning("No guardians found for student {StudentId} for absence alert.", command.StudentId);
            await _db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }

        foreach (var guardian in guardians)
        {
            var deviceToken = await _deviceTokenRegistry.GetActiveDeviceTokenAsync(command.TenantId, guardian.GuardianId, cancellationToken);

            // Channel: Push first if active device token exists, otherwise SMS fallback immediately per ATT-012
            var channel = !string.IsNullOrWhiteSpace(deviceToken)
                ? DeliveryChannel.Push
                : DeliveryChannel.Sms;

            var destination = channel == DeliveryChannel.Push
                ? deviceToken!
                : guardian.Mobile;

            if (string.IsNullOrWhiteSpace(destination))
            {
                continue;
            }

            var guardianDedupeKey = $"{baseDedupeKey}:{guardian.GuardianId}:{channel}";
            var delivery = Delivery.Create(
                command.TenantId,
                notification.Id,
                guardian.GuardianId,
                "Guardian",
                channel,
                destination,
                "en",
                guardianDedupeKey);

            notification.AddDelivery(delivery);
            await _db.Deliveries.AddAsync(delivery, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}

public record ProcessAbsenceCorrectionCommand(
    Guid TenantId,
    Guid StudentId,
    DateOnly Date,
    int? Period = null) : ICommand<bool>;

public class ProcessAbsenceCorrectionCommandHandler : ICommandHandler<ProcessAbsenceCorrectionCommand, bool>
{
    private readonly IMessagingDbContext _db;
    private readonly IStudentDirectory _studentDirectory;
    private readonly IGuardianLinks _guardianLinks;
    private readonly IDeviceTokenRegistry _deviceTokenRegistry;
    private readonly ITenantService _tenantService;
    private readonly ITemplateRenderer _templateRenderer;

    public ProcessAbsenceCorrectionCommandHandler(
        IMessagingDbContext db,
        IStudentDirectory studentDirectory,
        IGuardianLinks guardianLinks,
        IDeviceTokenRegistry deviceTokenRegistry,
        ITenantService tenantService,
        ITemplateRenderer templateRenderer)
    {
        _db = db;
        _studentDirectory = studentDirectory;
        _guardianLinks = guardianLinks;
        _deviceTokenRegistry = deviceTokenRegistry;
        _tenantService = tenantService;
        _templateRenderer = templateRenderer;
    }

    public async Task<Result<bool>> HandleAsync(ProcessAbsenceCorrectionCommand command, CancellationToken cancellationToken = default)
    {
        var student = await _studentDirectory.GetStudentByIdAsync(command.TenantId, command.StudentId, cancellationToken);
        if (student == null) return Result<bool>.Success(false);

        var school = await _tenantService.GetSchoolByIdAsync(command.TenantId, cancellationToken);
        var schoolName = school?.Name ?? "School";

        var template = await _db.MessageTemplates.FirstOrDefaultAsync(
            t => t.TenantId == command.TenantId && t.TemplateKey == "absence_correction",
            cancellationToken) ?? MessageTemplate.CreateStandardDltTemplates(command.TenantId).First(t => t.TemplateKey == "absence_correction");

        var variables = new Dictionary<string, string>
        {
            ["student_name"] = student.FullName,
            ["date"] = command.Date.ToString("dd-MMM-yyyy"),
            ["school_name"] = schoolName
        };

        var body = _templateRenderer.Render(template.ContentPattern, variables);

        var notification = Notification.Create(
            command.TenantId,
            Guid.Empty,
            "System",
            NotificationType.AbsenceCorrection,
            NotificationPriority.Default,
            "Attendance Correction",
            body,
            AudienceType.Student,
            command.StudentId);

        await _db.Notifications.AddAsync(notification, cancellationToken);

        var guardians = await _guardianLinks.GetGuardiansForStudentAsync(command.TenantId, command.StudentId, cancellationToken);

        foreach (var guardian in guardians)
        {
            var deviceToken = await _deviceTokenRegistry.GetActiveDeviceTokenAsync(command.TenantId, guardian.GuardianId, cancellationToken);
            var destination = !string.IsNullOrWhiteSpace(deviceToken) ? deviceToken : guardian.Mobile;
            if (string.IsNullOrWhiteSpace(destination)) continue;

            var channel = !string.IsNullOrWhiteSpace(deviceToken) ? DeliveryChannel.Push : DeliveryChannel.Sms;
            var dedupeKey = $"corr:{command.StudentId}:{command.Date:yyyy-MM-dd}:{guardian.GuardianId}";

            var delivery = Delivery.Create(
                command.TenantId,
                notification.Id,
                guardian.GuardianId,
                "Guardian",
                channel,
                destination,
                "en",
                dedupeKey);

            notification.AddDelivery(delivery);
            await _db.Deliveries.AddAsync(delivery, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}

public record ProcessMarksPublishedCommand(
    Guid TenantId,
    Guid ExamId,
    Guid SectionId,
    Guid PublishedByUserId) : ICommand<bool>;

public class ProcessMarksPublishedCommandHandler : ICommandHandler<ProcessMarksPublishedCommand, bool>
{
    private readonly IMessagingDbContext _db;
    private readonly IStudentDirectory _studentDirectory;
    private readonly IGuardianLinks _guardianLinks;
    private readonly IDeviceTokenRegistry _deviceTokenRegistry;

    public ProcessMarksPublishedCommandHandler(
        IMessagingDbContext db,
        IStudentDirectory studentDirectory,
        IGuardianLinks guardianLinks,
        IDeviceTokenRegistry deviceTokenRegistry)
    {
        _db = db;
        _studentDirectory = studentDirectory;
        _guardianLinks = guardianLinks;
        _deviceTokenRegistry = deviceTokenRegistry;
    }

    public async Task<Result<bool>> HandleAsync(ProcessMarksPublishedCommand command, CancellationToken cancellationToken = default)
    {
        // ACA-009: Text contains NO marks or grades in the notification
        var title = "Exam Results Published";
        var body = "Exam results have been published. Please check the Vidyalaya app for details.";

        var notification = Notification.Create(
            command.TenantId,
            command.PublishedByUserId,
            "SchoolAdmin",
            NotificationType.MarksPublished,
            NotificationPriority.Default,
            title,
            body,
            AudienceType.Section,
            command.SectionId);

        await _db.Notifications.AddAsync(notification, cancellationToken);

        var students = await _studentDirectory.GetStudentsBySectionAsync(command.TenantId, command.SectionId, cancellationToken);
        foreach (var student in students)
        {
            var guardians = await _guardianLinks.GetGuardiansForStudentAsync(command.TenantId, student.Id, cancellationToken);
            foreach (var guardian in guardians)
            {
                var deviceToken = await _deviceTokenRegistry.GetActiveDeviceTokenAsync(command.TenantId, guardian.GuardianId, cancellationToken);
                var destination = !string.IsNullOrWhiteSpace(deviceToken) ? deviceToken : guardian.Mobile;
                if (string.IsNullOrWhiteSpace(destination)) continue;

                var channel = !string.IsNullOrWhiteSpace(deviceToken) ? DeliveryChannel.Push : DeliveryChannel.Sms;
                var dedupeKey = $"marks:{command.ExamId}:{student.Id}:{guardian.GuardianId}";

                var delivery = Delivery.Create(
                    command.TenantId,
                    notification.Id,
                    guardian.GuardianId,
                    "Guardian",
                    channel,
                    destination,
                    "en",
                    dedupeKey);

                notification.AddDelivery(delivery);
                await _db.Deliveries.AddAsync(delivery, cancellationToken);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}

public record ProcessReportCardGeneratedCommand(
    Guid TenantId,
    Guid ReportCardId,
    Guid StudentId,
    string StudentName,
    Guid ExamId,
    string ExamName) : ICommand<bool>;

public class ProcessReportCardGeneratedCommandHandler : ICommandHandler<ProcessReportCardGeneratedCommand, bool>
{
    private readonly IMessagingDbContext _db;
    private readonly IGuardianLinks _guardianLinks;
    private readonly IDeviceTokenRegistry _deviceTokenRegistry;

    public ProcessReportCardGeneratedCommandHandler(
        IMessagingDbContext db,
        IGuardianLinks guardianLinks,
        IDeviceTokenRegistry deviceTokenRegistry)
    {
        _db = db;
        _guardianLinks = guardianLinks;
        _deviceTokenRegistry = deviceTokenRegistry;
    }

    public async Task<Result<bool>> HandleAsync(ProcessReportCardGeneratedCommand command, CancellationToken cancellationToken = default)
    {
        // ACA-009: Text contains NO marks or grades in the notification
        var title = "Report Card Available";
        var body = $"Report card for {command.StudentName} ({command.ExamName}) is now available in Vidyalaya app.";

        var notification = Notification.Create(
            command.TenantId,
            Guid.Empty,
            "System",
            NotificationType.ReportCardAvailable,
            NotificationPriority.Default,
            title,
            body,
            AudienceType.Student,
            command.StudentId);

        await _db.Notifications.AddAsync(notification, cancellationToken);

        var guardians = await _guardianLinks.GetGuardiansForStudentAsync(command.TenantId, command.StudentId, cancellationToken);
        foreach (var guardian in guardians)
        {
            var deviceToken = await _deviceTokenRegistry.GetActiveDeviceTokenAsync(command.TenantId, guardian.GuardianId, cancellationToken);
            var destination = !string.IsNullOrWhiteSpace(deviceToken) ? deviceToken : guardian.Mobile;
            if (string.IsNullOrWhiteSpace(destination)) continue;

            var channel = !string.IsNullOrWhiteSpace(deviceToken) ? DeliveryChannel.Push : DeliveryChannel.Sms;
            var dedupeKey = $"rc:{command.ReportCardId}:{guardian.GuardianId}";

            var delivery = Delivery.Create(
                command.TenantId,
                notification.Id,
                guardian.GuardianId,
                "Guardian",
                channel,
                destination,
                "en",
                dedupeKey);

            notification.AddDelivery(delivery);
            await _db.Deliveries.AddAsync(delivery, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
