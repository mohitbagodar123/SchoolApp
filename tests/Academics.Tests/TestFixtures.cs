using Microsoft.EntityFrameworkCore;
using School.Academics.Application.Common;
using School.Academics.Infrastructure.Persistence;
using School.Attendance.Contracts;
using School.Attendance.Contracts.DTOs;
using School.Identity.Contracts;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Outbox;
using School.Tenancy.Contracts;
using School.Tenancy.Contracts.DTOs;

namespace School.Academics.Tests;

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

public class TestStudentDirectory : IStudentDirectory
{
    public List<StudentSummaryDto> Students { get; set; } = [];
    public Dictionary<Guid, HashSet<Guid>> ElectivesByStudent { get; set; } = [];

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

    public Task<Dictionary<Guid, HashSet<Guid>>> GetStudentElectiveSubjectIdsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> studentIds,
        Guid? academicYearId = null,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<Guid, HashSet<Guid>>();
        foreach (var id in studentIds)
        {
            if (ElectivesByStudent.TryGetValue(id, out var set))
            {
                result[id] = set;
            }
        }
        return Task.FromResult(result);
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
            "Delhi Public School",
            "DPS001",
            "CBSE",
            "Asia/Kolkata",
            ["en", "hi"],
            "Active",
            null,
            1000,
            "admin@dps.edu.in",
            "+919876543210",
            DateTimeOffset.UtcNow);

        return Task.FromResult<SchoolDto?>(school);
    }

    public Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken cancellationToken = default)
    {
        var school = School ?? new SchoolDto(
            Guid.NewGuid(),
            "Delhi Public School",
            "DPS001",
            "CBSE",
            "Asia/Kolkata",
            ["en", "hi"],
            "Active",
            null,
            1000,
            "admin@dps.edu.in",
            "+919876543210",
            DateTimeOffset.UtcNow);

        return Task.FromResult(new List<SchoolDto> { school });
    }

    public Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);

    public Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);

    public Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);
}

public class TestAttendanceService : IAttendanceService
{
    public StudentAttendanceSummaryDto? Summary { get; set; }

    public Task<StudentAttendanceSummaryDto?> GetStudentAttendanceSummaryAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        var summary = Summary ?? new StudentAttendanceSummaryDto(
            studentId,
            180,
            165,
            10,
            5,
            0,
            0,
            91.67,
            []);

        return Task.FromResult<StudentAttendanceSummaryDto?>(summary);
    }

    public Task<List<MissingAttendanceSectionDto>> GetMissingAttendanceSectionsAsync(Guid tenantId, DateOnly date, int? period = null, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<MissingAttendanceSectionDto>());
    }

    public Task<DailyAttendanceSummaryDto> GetDailyAttendanceSummaryAsync(Guid tenantId, DateOnly date, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new DailyAttendanceSummaryDto(100, 95, 5, 95.0));
    }

    public Task<List<DailyAttendanceTrendPointDto>> GetAttendanceTrendAsync(Guid tenantId, DateOnly endDate, int days = 6, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<DailyAttendanceTrendPointDto>());
    }

    public Task<ClassAttendanceReportDto?> GetClassAttendanceReportAsync(Guid tenantId, Guid sectionId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<ClassAttendanceReportDto?>(null);
    }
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
    public static (AcademicsDbContext db, Guid tenantId, TenantContext tenantContext) CreateInMemory(string? dbName = null)
    {
        var tenantId = Guid.CreateVersion7();
        var tenantContext = new TenantContext();
        tenantContext.SetTenantId(tenantId);

        var options = new DbContextOptionsBuilder<AcademicsDbContext>()
            .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
            .Options;

        var db = new AcademicsDbContext(options, tenantContext);
        return (db, tenantId, tenantContext);
    }
}
