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
        if (rows.Count == 0)
        {
            return new ImportApplyResultDto(0, 0, Guardians: []);
        }

        var admissionNumbers = rows
            .Select(r => r.AdmissionNumber.Trim())
            .Where(a => !string.IsNullOrEmpty(a))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var existingStudents = admissionNumbers.Count > 0
            ? await _db.Students
                .Where(s => s.TenantId == tenantId && admissionNumbers.Contains(s.AdmissionNumber))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];
        var studentsByAdmNo = existingStudents.ToDictionary(s => s.AdmissionNumber, StringComparer.Ordinal);

        var allGuardianMobileCandidates = rows
            .Where(r => !string.IsNullOrWhiteSpace(r.GuardianMobile))
            .SelectMany(r => IndianMobileNormalizer.GetMatchCandidates(r.GuardianMobile!))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var existingGuardians = allGuardianMobileCandidates.Count > 0
            ? await _db.Guardians
                .Where(g => g.TenantId == tenantId && g.DeletedAt == null && allGuardianMobileCandidates.Contains(g.Mobile))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];
        var guardiansByMobile = new Dictionary<string, Guardian>(StringComparer.Ordinal);
        foreach (var g in existingGuardians)
        {
            guardiansByMobile.TryAdd(g.Mobile, g);
        }

        var existingStudentIds = existingStudents.Select(s => s.Id).ToList();
        var existingGuardianIds = existingGuardians.Select(g => g.Id).ToList();
        var existingLinks = (existingStudentIds.Count > 0 && existingGuardianIds.Count > 0)
            ? await _db.GuardianStudentLinks
                .Where(l => l.TenantId == tenantId &&
                            existingStudentIds.Contains(l.StudentId) &&
                            existingGuardianIds.Contains(l.GuardianId))
                .Select(l => new { l.GuardianId, l.StudentId })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];
        var linkKeys = existingLinks.Select(l => (l.GuardianId, l.StudentId)).ToHashSet();

        var created = 0;
        var updated = 0;
        var now = DateTimeOffset.UtcNow;
        var touchedGuardians = new Dictionary<Guid, ImportedGuardianInfo>();

        foreach (var row in rows)
        {
            var admNo = row.AdmissionNumber.Trim();
            if (!studentsByAdmNo.TryGetValue(admNo, out var student))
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
                studentsByAdmNo[admNo] = student;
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
                Guardian? guardian = null;
                foreach (var candidate in candidates)
                {
                    if (guardiansByMobile.TryGetValue(candidate, out guardian))
                    {
                        break;
                    }
                }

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
                    guardiansByMobile[mobile] = guardian;
                }

                if (linkKeys.Add((guardian.Id, student.Id)))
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
        if (rows.Count == 0)
        {
            return new ImportApplyResultDto(0, 0, Staff: []);
        }

        var employeeCodes = rows
            .Select(r => r.EmployeeCode.Trim())
            .Where(c => !string.IsNullOrEmpty(c))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var existingStaff = employeeCodes.Count > 0
            ? await _db.Staff
                .Where(s => s.TenantId == tenantId && employeeCodes.Contains(s.EmployeeCode))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];
        var staffByCode = existingStaff.ToDictionary(s => s.EmployeeCode, StringComparer.Ordinal);

        var created = 0;
        var updated = 0;
        var now = DateTimeOffset.UtcNow;
        var touchedStaff = new Dictionary<Guid, ImportedStaffInfo>();

        foreach (var row in rows)
        {
            var empCode = row.EmployeeCode.Trim();
            var validatedRole = NormalizeStaffRole(row.Role);
            if (!staffByCode.TryGetValue(empCode, out var staff))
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
                staffByCode[empCode] = staff;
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
        if (rows.Count == 0)
        {
            return new ImportApplyResultDto(0, 0, Guardians: []);
        }

        var allMobileCandidates = rows
            .SelectMany(r => IndianMobileNormalizer.GetMatchCandidates(r.Mobile))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var existingGuardians = allMobileCandidates.Count > 0
            ? await _db.Guardians
                .Where(g => g.TenantId == tenantId && allMobileCandidates.Contains(g.Mobile))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false)
            : [];
        var guardiansByMobile = new Dictionary<string, Guardian>(StringComparer.Ordinal);
        foreach (var g in existingGuardians)
        {
            guardiansByMobile.TryAdd(g.Mobile, g);
        }

        var created = 0;
        var updated = 0;
        var now = DateTimeOffset.UtcNow;
        var touchedGuardians = new Dictionary<Guid, ImportedGuardianInfo>();

        foreach (var row in rows)
        {
            var mobile = IndianMobileNormalizer.Normalize(row.Mobile);
            var candidates = IndianMobileNormalizer.GetMatchCandidates(row.Mobile);
            Guardian? guardian = null;
            foreach (var candidate in candidates)
            {
                if (guardiansByMobile.TryGetValue(candidate, out guardian))
                {
                    break;
                }
            }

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
                guardiansByMobile[mobile] = guardian;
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
