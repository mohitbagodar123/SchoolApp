using Microsoft.EntityFrameworkCore;
using School.Attendance.Application.Common;
using School.Attendance.Infrastructure.Persistence;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;

namespace School.Attendance.Tests;

public class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; } = Guid.CreateVersion7();
    public Guid? TenantId { get; set; }
    public string? Role { get; set; } = "Teacher";
    public Guid? MembershipId { get; set; } = Guid.CreateVersion7();
    public Guid? DeviceId { get; set; } = Guid.CreateVersion7();
    public int? PermissionVersion { get; set; } = 1;
    public bool IsAuthenticated { get; set; } = true;
}

public class TestSchoolSettingsService : ISchoolSettingsService
{
    public TimeSpan CutOffTime { get; set; } = TimeSpan.FromHours(11); // 11:00 AM

    public Task<SchoolSettingsDto?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var dto = new SchoolSettingsDto(
            tenantId,
            "Daily",
            CutOffTime,
            "CBSE",
            true,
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
            CutOffTime,
            3,
            "CalendarDays",
            [DayOfWeek.Sunday]));
    }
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

public class TestOutboxWriter : IOutboxWriter
{
    public List<(object Event, string Queue, Guid? TenantId)> EnqueuedEvents { get; } = [];

    public Task EnqueueAsync<TEvent>(TEvent domainEvent, Guid? tenantId = null, string queue = "default", CancellationToken cancellationToken = default) where TEvent : class
    {
        EnqueuedEvents.Add((domainEvent, queue, tenantId));
        return Task.CompletedTask;
    }

    public Task EnqueueMessageAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        EnqueuedEvents.Add((message, message.Queue, message.TenantId));
        return Task.CompletedTask;
    }
}

public static class TestContextFactory
{
    public static (AttendanceDbContext db, Guid tenantId, TenantContext tenantContext) CreateInMemory(string? dbName = null)
    {
        var tenantId = Guid.CreateVersion7();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var options = new DbContextOptionsBuilder<AttendanceDbContext>()
            .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
            .Options;

        var db = new AttendanceDbContext(options, tenantContext);
        return (db, tenantId, tenantContext);
    }
}
