using Microsoft.EntityFrameworkCore;
using School.Identity.Contracts;
using School.Messaging.Application.Common;
using School.Messaging.Infrastructure.Persistence;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;

namespace School.Messaging.Tests;

public class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; } = Guid.CreateVersion7();
    public Guid? TenantId { get; set; }
    public string? Role { get; set; } = "SchoolAdmin";
    public Guid? MembershipId { get; set; } = Guid.CreateVersion7();
    public Guid? DeviceId { get; set; } = Guid.CreateVersion7();
    public int? PermissionVersion { get; set; } = 1;
    public bool IsAuthenticated { get; set; } = true;
}

public class TestStudentDirectory : IStudentDirectory
{
    public List<StudentSummaryDto> Students { get; set; } = [];

    public Task<StudentSummaryDto?> GetStudentByIdAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Students.FirstOrDefault(s => s.Id == studentId));
    }

    public Task<List<StudentSummaryDto>> GetStudentsBySectionAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Students.Where(s => s.SectionId == sectionId).ToList());
    }

    public Task<int> GetActiveStudentCountAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Students.Count(s => s.IsActive));

    public Task<int> GetActiveStaffCountAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(10);
}

public class TestGuardianLinks : IGuardianLinks
{
    public Dictionary<Guid, List<GuardianLinkDto>> StudentGuardians { get; set; } = new();

    public Task<List<LinkedStudentDto>> GetLinkedStudentsForGuardianMobileAsync(Guid tenantId, string mobile, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<LinkedStudentDto>());
    }

    public Task<bool> HasServiceConsentAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }

    public Task<List<GuardianLinkDto>> GetGuardiansForStudentAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        if (StudentGuardians.TryGetValue(studentId, out var guardians))
        {
            return Task.FromResult(guardians);
        }

        return Task.FromResult(new List<GuardianLinkDto>());
    }
}

public class TestDeviceTokenRegistry : IDeviceTokenRegistry
{
    public Dictionary<Guid, string> Tokens { get; set; } = new();
    public List<string> InvalidatedTokens { get; } = new();

    public Task<string?> GetActiveDeviceTokenAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        Tokens.TryGetValue(userId, out var token);
        return Task.FromResult(token);
    }

    public Task InvalidateDeviceTokenAsync(Guid tenantId, string deviceToken, CancellationToken cancellationToken = default)
    {
        InvalidatedTokens.Add(deviceToken);
        var kvp = Tokens.FirstOrDefault(t => t.Value == deviceToken);
        if (kvp.Key != Guid.Empty)
        {
            Tokens.Remove(kvp.Key);
        }
        return Task.CompletedTask;
    }

    public Task RegisterDeviceTokenAsync(Guid tenantId, Guid userId, string deviceToken, string platform, CancellationToken cancellationToken = default)
    {
        Tokens[userId] = deviceToken;
        return Task.CompletedTask;
    }
}

public class TestTenantService : ITenantService
{
    public SchoolDto? School { get; set; }

    public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(true);
    }

    public Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var school = School ?? new SchoolDto(
            tenantId,
            "Greenwood International",
            "GWI001",
            "CBSE",
            "Asia/Kolkata",
            ["en", "hi"],
            "Active",
            null,
            1000,
            5000,
            120,
            "admin@greenwood.edu.in",
            "+919876543210",
            DateTimeOffset.UtcNow);

        return Task.FromResult<SchoolDto?>(school);
    }

    public Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken cancellationToken = default)
    {
        var school = School ?? new SchoolDto(
            Guid.NewGuid(),
            "Greenwood International",
            "GWI001",
            "CBSE",
            "Asia/Kolkata",
            ["en", "hi"],
            "Active",
            null,
            1000,
            5000,
            120,
            "admin@greenwood.edu.in",
            "+919876543210",
            DateTimeOffset.UtcNow);

        return Task.FromResult(new List<SchoolDto> { school });
    }

    public Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, int? smsMonthlyCap, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);

    public Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);

    public Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);
}

public class TestSchoolSettingsService : ISchoolSettingsService
{
    public bool SmsFallbackEnabled { get; set; } = true;

    public Task<SchoolSettingsDto?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var dto = new SchoolSettingsDto(
            tenantId,
            "Daily",
            TimeSpan.FromHours(11),
            "CBSE",
            SmsFallbackEnabled,
            ["en", "hi"]);

        return Task.FromResult<SchoolSettingsDto?>(dto);
    }

    public Task<StaffAttendanceSettingsDto> GetStaffAttendanceSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new StaffAttendanceSettingsDto(
            tenantId,
            28.6139,
            77.2090,
            150,
            false,
            new TimeSpan(8, 30, 0),
            15,
            TimeSpan.FromHours(11),
            3,
            "CalendarDays",
            [DayOfWeek.Sunday]));
    }
}

public class TestPushGateway : IPushGateway
{
    public List<(string Token, string Title, string Body)> SentPushes { get; } = new();
    public bool FailAll { get; set; }

    public Task<PushResult> SendPushAsync(
        Guid tenantId,
        string deviceToken,
        string title,
        string body,
        Dictionary<string, string>? data = null,
        CancellationToken cancellationToken = default)
    {
        if (FailAll)
        {
            return Task.FromResult(new PushResult(false, null, false, "GATEWAY_DOWN", "Simulated push outage."));
        }

        if (deviceToken.StartsWith("unregistered:", StringComparison.OrdinalIgnoreCase) || deviceToken == "invalid_token")
        {
            return Task.FromResult(new PushResult(false, null, true, "UNREGISTERED", "Device token unregistered."));
        }

        SentPushes.Add((deviceToken, title, body));
        return Task.FromResult(new PushResult(true, "fcm-" + Guid.NewGuid().ToString("N")[..12], false, null, null));
    }
}

public class TestSmsGateway : ISmsGateway
{
    public List<(string Dest, string DltTemplateId, string Body)> SentSms { get; } = new();
    public bool FailAll { get; set; }

    public Task<SmsResult> SendSmsAsync(
        Guid tenantId,
        string destinationNumber,
        string dltTemplateId,
        string dltPrincipalEntityId,
        string dltHeaderId,
        string messageText,
        CancellationToken cancellationToken = default)
    {
        if (FailAll)
        {
            return Task.FromResult(new SmsResult(false, null, "SMS_GATEWAY_DOWN", "Simulated SMS outage."));
        }

        if (string.IsNullOrWhiteSpace(dltTemplateId))
        {
            return Task.FromResult(new SmsResult(false, null, "DLT_TEMPLATE_MISSING", "Missing template id."));
        }

        SentSms.Add((destinationNumber, dltTemplateId, messageText));
        return Task.FromResult(new SmsResult(true, "SMS-" + Guid.NewGuid().ToString("N")[..8], null, null));
    }
}

public static class TestContextFactory
{
    public static (MessagingDbContext db, Guid tenantId, TenantContext tenantContext) CreateInMemory(string? dbName = null)
    {
        var tenantId = Guid.CreateVersion7();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var options = new DbContextOptionsBuilder<MessagingDbContext>()
            .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
            .Options;

        var db = new MessagingDbContext(options, tenantContext);
        return (db, tenantId, tenantContext);
    }
}
