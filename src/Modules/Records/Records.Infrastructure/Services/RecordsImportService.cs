using Microsoft.EntityFrameworkCore;
using School.Records.Application.Common;
using School.Records.Contracts;
using School.Records.Domain;
using School.Records.Domain.Entities;

namespace School.Records.Infrastructure.Services;

public class RecordsImportService : IRecordsImportService
{
    private readonly IRecordsDbContext _db;

    public RecordsImportService(IRecordsDbContext db)
    {
        _db = db;
    }

    public async Task<ImportApplyResultDto> ImportStudentsAsync(
        Guid tenantId,
        IReadOnlyList<StudentImportRowDto> rows,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var created = 0;
        var updated = 0;
        var now = DateTimeOffset.UtcNow;
        var touchedGuardians = new Dictionary<Guid, ImportedGuardianInfo>();

        foreach (var row in rows)
        {
            var admNo = row.AdmissionNumber.Trim();
            var student = await _db.Students
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.AdmissionNumber == admNo, cancellationToken)
                .ConfigureAwait(false);

            if (student is null)
            {
                student = new Student
                {
                    TenantId = tenantId,
                    AdmissionNumber = admNo,
                    FirstName = row.FirstName.Trim(),
                    LastName = row.LastName.Trim(),
                    DateOfBirth = row.DateOfBirth,
                    Gender = string.IsNullOrWhiteSpace(row.Gender) ? "Other" : row.Gender.Trim(),
                    CurrentClassRoomId = row.ClassRoomId,
                    CurrentSectionId = row.SectionId,
                    RollNumber = row.RollNumber?.Trim(),
                    Address = row.Address?.Trim(),
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _db.Students.Add(student);
                created++;
            }
            else
            {
                student.UpdateProfile(
                    row.FirstName,
                    row.LastName,
                    row.DateOfBirth,
                    string.IsNullOrWhiteSpace(row.Gender) ? student.Gender : row.Gender.Trim(),
                    row.Address,
                    student.PreviousSchool,
                    student.PhotoUrl);
                student.AssignSection(row.ClassRoomId, row.SectionId, row.RollNumber);
                if (student.DeletedAt.HasValue)
                {
                    student.Restore();
                }
                updated++;
            }

            if (!string.IsNullOrWhiteSpace(row.GuardianMobile))
            {
                var mobile = IndianMobileNormalizer.Normalize(row.GuardianMobile);
                var candidates = IndianMobileNormalizer.GetMatchCandidates(row.GuardianMobile);
                var guardian = await _db.Guardians
                    .FirstOrDefaultAsync(g => g.TenantId == tenantId && g.DeletedAt == null && candidates.Contains(g.Mobile), cancellationToken)
                    .ConfigureAwait(false);

                if (guardian is null)
                {
                    var (gFirst, gLast) = SplitFullName(row.GuardianName, row.LastName);
                    guardian = new Guardian
                    {
                        TenantId = tenantId,
                        Mobile = mobile,
                        FirstName = gFirst,
                        LastName = gLast,
                        Address = row.Address?.Trim(),
                        CreatedAt = now,
                        UpdatedAt = now
                    };
                    _db.Guardians.Add(guardian);
                }

                var linkExists = await _db.GuardianStudentLinks
                    .AnyAsync(l => l.TenantId == tenantId && l.GuardianId == guardian.Id && l.StudentId == student.Id, cancellationToken)
                    .ConfigureAwait(false);

                if (!linkExists)
                {
                    _db.GuardianStudentLinks.Add(new GuardianStudentLink
                    {
                        TenantId = tenantId,
                        GuardianId = guardian.Id,
                        StudentId = student.Id,
                        Relationship = string.IsNullOrWhiteSpace(row.GuardianRelationship) ? "Parent" : row.GuardianRelationship.Trim(),
                        IsPrimaryContact = true,
                        CanPickUp = true,
                        CreatedAt = now,
                        UpdatedAt = now
                    });
                }

                touchedGuardians[guardian.Id] = new ImportedGuardianInfo(
                    guardian.Id,
                    $"{guardian.FirstName} {guardian.LastName}".Trim(),
                    guardian.Mobile,
                    guardian.Email);
            }
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new ImportApplyResultDto(created, updated, Guardians: touchedGuardians.Values.ToList());
    }

    public async Task<ImportApplyResultDto> ImportStaffAsync(
        Guid tenantId,
        IReadOnlyList<StaffImportRowDto> rows,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var created = 0;
        var updated = 0;
        var now = DateTimeOffset.UtcNow;
        var touchedStaff = new Dictionary<Guid, ImportedStaffInfo>();

        foreach (var row in rows)
        {
            var empCode = row.EmployeeCode.Trim();
            var validatedRole = NormalizeStaffRole(row.Role);
            var staff = await _db.Staff
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.EmployeeCode == empCode, cancellationToken)
                .ConfigureAwait(false);

            if (staff is null)
            {
                staff = new Staff
                {
                    TenantId = tenantId,
                    EmployeeCode = empCode,
                    FirstName = row.FirstName.Trim(),
                    LastName = row.LastName.Trim(),
                    Email = row.Email.Trim().ToLowerInvariant(),
                    Mobile = IndianMobileNormalizer.Normalize(row.Mobile),
                    Role = validatedRole ?? "Teacher",
                    Designation = row.Designation?.Trim(),
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _db.Staff.Add(staff);
                created++;
            }
            else
            {
                staff.FirstName = row.FirstName.Trim();
                staff.LastName = row.LastName.Trim();
                staff.Email = row.Email.Trim().ToLowerInvariant();
                staff.Mobile = IndianMobileNormalizer.Normalize(row.Mobile);
                staff.Role = validatedRole ?? staff.Role;
                staff.Designation = row.Designation?.Trim();
                staff.DeletedAt = null;
                staff.UpdatedAt = now;
                updated++;
            }

            touchedStaff[staff.Id] = new ImportedStaffInfo(
                staff.Id,
                $"{staff.FirstName} {staff.LastName}".Trim(),
                staff.Email,
                staff.Mobile,
                staff.Role);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new ImportApplyResultDto(created, updated, Staff: touchedStaff.Values.ToList());
    }

    public async Task<ImportApplyResultDto> ImportGuardiansAsync(
        Guid tenantId,
        IReadOnlyList<GuardianImportRowDto> rows,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var created = 0;
        var updated = 0;
        var now = DateTimeOffset.UtcNow;
        var touchedGuardians = new Dictionary<Guid, ImportedGuardianInfo>();

        foreach (var row in rows)
        {
            var mobile = IndianMobileNormalizer.Normalize(row.Mobile);
            var candidates = IndianMobileNormalizer.GetMatchCandidates(row.Mobile);
            var guardian = await _db.Guardians
                .FirstOrDefaultAsync(g => g.TenantId == tenantId && candidates.Contains(g.Mobile), cancellationToken)
                .ConfigureAwait(false);

            if (guardian is null)
            {
                guardian = new Guardian
                {
                    TenantId = tenantId,
                    Mobile = mobile,
                    FirstName = row.FirstName.Trim(),
                    LastName = row.LastName.Trim(),
                    Email = row.Email?.Trim().ToLowerInvariant(),
                    Address = row.Address?.Trim(),
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _db.Guardians.Add(guardian);
                created++;
            }
            else
            {
                guardian.FirstName = row.FirstName.Trim();
                guardian.LastName = row.LastName.Trim();
                guardian.Email = row.Email?.Trim().ToLowerInvariant();
                guardian.Address = row.Address?.Trim();
                guardian.DeletedAt = null;
                guardian.UpdatedAt = now;
                updated++;
            }
            touchedGuardians[guardian.Id] = new ImportedGuardianInfo(
                guardian.Id,
                $"{guardian.FirstName} {guardian.LastName}".Trim(),
                guardian.Mobile,
                guardian.Email);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new ImportApplyResultDto(created, updated, Guardians: touchedGuardians.Values.ToList());
    }

    private static readonly HashSet<string> AllowedStaffRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Teacher", "SchoolAdmin", "Principal", "Accountant", "Staff", "Librarian", "Clerk"
    };

    private static string? NormalizeStaffRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return null;
        }

        var trimmed = role.Trim();
        return AllowedStaffRoles.TryGetValue(trimmed, out var canonical) ? canonical : "Teacher";
    }

    private static (string FirstName, string LastName) SplitFullName(string? fullName, string fallbackLastName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return ("Guardian", fallbackLastName.Trim());
        }

        var parts = fullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1
            ? (parts[0], fallbackLastName.Trim())
            : (parts[0], parts[1]);
    }
}
