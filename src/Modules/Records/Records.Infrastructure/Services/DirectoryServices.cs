using Microsoft.EntityFrameworkCore;
using School.Records.Application.Common;
using School.Records.Contracts;
using School.Records.Contracts.DTOs;
using School.Records.Domain;
using School.SharedKernel.MultiTenancy;

namespace School.Records.Infrastructure.Services;

public class StudentDirectoryService : IStudentDirectory
{
    private readonly IRecordsDbContext _db;
    private readonly ISystemScope _systemScope;

    public StudentDirectoryService(IRecordsDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<StudentSummaryDto?> GetStudentByIdAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Student Directory lookup");

        var student = await _db.Students
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == studentId && s.DeletedAt == null, cancellationToken);

        if (student is null)
        {
            return null;
        }

        return new StudentSummaryDto(
            student.Id,
            student.AdmissionNumber,
            student.FirstName,
            student.LastName,
            student.FullName,
            student.CurrentClassRoomId,
            student.CurrentSectionId,
            student.RollNumber,
            student.PhotoUrl,
            student.IsActive);
    }

    public async Task<List<StudentSummaryDto>> GetStudentsBySectionAsync(Guid tenantId, Guid sectionId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Student Section roster lookup");

        var students = await _db.Students
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.CurrentSectionId == sectionId && s.IsActive && s.DeletedAt == null)
            .OrderBy(s => s.RollNumber)
            .ThenBy(s => s.LastName)
            .Select(s => new StudentSummaryDto(
                s.Id,
                s.AdmissionNumber,
                s.FirstName,
                s.LastName,
                s.FullName,
                s.CurrentClassRoomId,
                s.CurrentSectionId,
                s.RollNumber,
                s.PhotoUrl,
                s.IsActive))
            .ToListAsync(cancellationToken);

        return students;
    }

    public async Task<Dictionary<Guid, HashSet<Guid>>> GetStudentElectiveSubjectIdsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> studentIds,
        Guid? academicYearId = null,
        CancellationToken cancellationToken = default)
    {
        if (studentIds.Count == 0)
        {
            return new Dictionary<Guid, HashSet<Guid>>();
        }

        using var scope = _systemScope.Begin("Cross-module Student Electives lookup");

        var query = _db.StudentElectives
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId && studentIds.Contains(e.StudentId));

        if (academicYearId.HasValue && academicYearId.Value != Guid.Empty)
        {
            query = query.Where(e => e.AcademicYearId == academicYearId.Value);
        }

        var rows = await query
            .Select(e => new { e.StudentId, e.SubjectId })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.StudentId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.SubjectId).ToHashSet());
    }

    public async Task<List<StudentSummaryDto>> GetStudentsByClassAsync(Guid tenantId, Guid classRoomId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Student Class roster lookup");

        return await _db.Students
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.CurrentClassRoomId == classRoomId && s.IsActive && s.DeletedAt == null)
            .OrderBy(s => s.RollNumber)
            .ThenBy(s => s.LastName)
            .Select(s => new StudentSummaryDto(
                s.Id,
                s.AdmissionNumber,
                s.FirstName,
                s.LastName,
                s.FullName,
                s.CurrentClassRoomId,
                s.CurrentSectionId,
                s.RollNumber,
                s.PhotoUrl,
                s.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetActiveStudentCountAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Active Student count lookup");

        return await _db.Students
            .IgnoreQueryFilters()
            .AsNoTracking()
            .CountAsync(s => s.TenantId == tenantId && s.IsActive && s.DeletedAt == null, cancellationToken);
    }

    public async Task<Dictionary<Guid, int>> GetActiveStudentCountsByTenantAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Active Student counts by tenant lookup");

        return await _db.Students
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.IsActive && s.DeletedAt == null)
            .GroupBy(s => s.TenantId)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);
    }

    public async Task<int> GetActiveStaffCountAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Active Staff count lookup");

        return await _db.Staff
            .IgnoreQueryFilters()
            .AsNoTracking()
            .CountAsync(s => s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);
    }
}

public class GuardianLinksService : IGuardianLinks
{
    private readonly IRecordsDbContext _db;
    private readonly ISystemScope _systemScope;

    public GuardianLinksService(IRecordsDbContext db, ISystemScope systemScope)
    {
        _db = db;
        _systemScope = systemScope;
    }

    public async Task<List<LinkedStudentDto>> GetLinkedStudentsForGuardianMobileAsync(Guid tenantId, string mobile, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Guardian linked children lookup");

        var candidates = IndianMobileNormalizer.GetMatchCandidates(mobile);
        if (candidates.Count == 0)
        {
            return [];
        }

        var guardianIds = await _db.Guardians
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(g => g.TenantId == tenantId && g.DeletedAt == null && candidates.Contains(g.Mobile))
            .Select(g => g.Id)
            .ToListAsync(cancellationToken);

        if (guardianIds.Count == 0)
        {
            return [];
        }

        var links = await _db.GuardianStudentLinks
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(l => l.Student)
            .Where(l => l.TenantId == tenantId && guardianIds.Contains(l.GuardianId) && l.Student != null && l.Student.DeletedAt == null)
            .OrderBy(l => l.Student!.FirstName)
            .ThenBy(l => l.Student!.LastName)
            .ToListAsync(cancellationToken);

        var distinctLinks = links
            .GroupBy(l => l.StudentId)
            .Select(g => g.OrderByDescending(x => x.IsPrimaryContact).First())
            .ToList();

        var studentIds = distinctLinks.Select(l => l.StudentId).ToList();

        var consentedStudentIds = await _db.ConsentRecords
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && studentIds.Contains(c.StudentId) && guardianIds.Contains(c.GuardianId) && c.Purpose == "ServiceDelivery" && c.IsGranted)
            .Select(c => c.StudentId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return distinctLinks.Select(l => new LinkedStudentDto(
            l.StudentId,
            l.Student!.AdmissionNumber,
            l.Student.FullName,
            l.Student.CurrentClassRoomId,
            l.Student.CurrentSectionId,
            l.Student.RollNumber,
            l.Relationship,
            l.IsPrimaryContact,
            consentedStudentIds.Contains(l.StudentId))).ToList();
    }

    public async Task<bool> HasServiceConsentAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Consent verification");

        return await _db.ConsentRecords
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(c => c.TenantId == tenantId && c.StudentId == studentId && c.Purpose == "ServiceDelivery" && c.IsGranted, cancellationToken);
    }

    public async Task<List<GuardianLinkDto>> GetGuardiansForStudentAsync(Guid tenantId, Guid studentId, CancellationToken cancellationToken = default)
    {
        using var scope = _systemScope.Begin("Cross-module Student guardians lookup");

        var links = await _db.GuardianStudentLinks
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(l => l.Guardian)
            .Where(l => l.TenantId == tenantId && l.StudentId == studentId && l.Guardian != null && l.Guardian.DeletedAt == null)
            .ToListAsync(cancellationToken);

        return links.Select(l => new GuardianLinkDto(
            l.GuardianId,
            l.Guardian!.FullName,
            l.Guardian.Mobile,
            l.Relationship,
            l.IsPrimaryContact,
            l.CanPickUp)).ToList();
    }
}
