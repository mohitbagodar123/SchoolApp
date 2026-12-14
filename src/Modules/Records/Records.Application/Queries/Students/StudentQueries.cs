using Microsoft.EntityFrameworkCore;
using School.Identity.Contracts;
using School.Records.Application.Common;
using School.Records.Contracts.DTOs;
using School.Records.Domain;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Queries.Students;

public record SearchStudentsQuery(
    string? SearchTerm,
    Guid? ClassRoomId,
    Guid? SectionId,
    int Page = 1,
    int PageSize = 50) : IQuery<List<StudentSummaryDto>>;

public record CountStudentsQuery(
    string? SearchTerm,
    Guid? ClassRoomId,
    Guid? SectionId) : IQuery<int>;

internal static class StudentSearchFilterHelper
{
    public static async Task<IQueryable<Domain.Entities.Student>?> BuildFilteredQueryAsync(
        IRecordsDbContext db,
        ICurrentUser? currentUser,
        IUserDirectory? userDirectory,
        string? searchTerm,
        Guid? classRoomId,
        Guid? sectionId,
        CancellationToken cancellationToken)
    {
        var dbQuery = db.Students.AsNoTracking().Where(s => s.IsActive && s.DeletedAt == null);

        if (currentUser is { IsAuthenticated: true } &&
            (string.Equals(currentUser.Role, "Parent", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(currentUser.Role, "Student", StringComparison.OrdinalIgnoreCase)))
        {
            var mobile = currentUser.UserId.HasValue && userDirectory is not null
                ? await userDirectory.GetUserMobileAsync(currentUser.UserId.Value, cancellationToken)
                : null;
            if (string.IsNullOrWhiteSpace(mobile))
            {
                return null;
            }

            var cleanMobile = mobile.Trim();
            dbQuery = dbQuery.Where(s => s.GuardianLinks.Any(l => l.Guardian != null && l.Guardian.DeletedAt == null && l.Guardian.Mobile == cleanMobile));
        }

        if (classRoomId.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.CurrentClassRoomId == classRoomId.Value);
        }

        if (sectionId.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.CurrentSectionId == sectionId.Value);
        }

        // Fast search per STU-006 (admission number, first name, last name, roll number)
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            var upperTerm = term.ToUpperInvariant();
            dbQuery = dbQuery.Where(s =>
                s.AdmissionNumber.ToUpper().Contains(upperTerm) ||
                s.FirstName.ToUpper().Contains(upperTerm) ||
                s.LastName.ToUpper().Contains(upperTerm) ||
                s.RollNumber == term);
        }

        return dbQuery;
    }
}

public class CountStudentsQueryHandler : IQueryHandler<CountStudentsQuery, int>
{
    private readonly IRecordsDbContext _db;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;

    public CountStudentsQueryHandler(
        IRecordsDbContext db,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null)
    {
        _db = db;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
    }

    public async Task<Result<int>> HandleAsync(CountStudentsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var dbQuery = await StudentSearchFilterHelper.BuildFilteredQueryAsync(
            _db,
            _currentUser,
            _userDirectory,
            query.SearchTerm,
            query.ClassRoomId,
            query.SectionId,
            cancellationToken);

        if (dbQuery is null)
        {
            return Result<int>.Success(0);
        }

        var count = await dbQuery.CountAsync(cancellationToken);
        return Result<int>.Success(count);
    }
}

public class SearchStudentsQueryHandler : IQueryHandler<SearchStudentsQuery, List<StudentSummaryDto>>
{
    private readonly IRecordsDbContext _db;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;

    public SearchStudentsQueryHandler(
        IRecordsDbContext db,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null)
    {
        _db = db;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
    }

    public async Task<Result<List<StudentSummaryDto>>> HandleAsync(SearchStudentsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var dbQuery = await StudentSearchFilterHelper.BuildFilteredQueryAsync(
            _db,
            _currentUser,
            _userDirectory,
            query.SearchTerm,
            query.ClassRoomId,
            query.SectionId,
            cancellationToken);

        if (dbQuery is null)
        {
            return Result<List<StudentSummaryDto>>.Success([]);
        }

        var students = await dbQuery
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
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

        return Result<List<StudentSummaryDto>>.Success(students);
    }
}

public record GetStudentByIdQuery(Guid StudentId) : IQuery<StudentDetailDto>;

public class GetStudentByIdQueryHandler : IQueryHandler<GetStudentByIdQuery, StudentDetailDto>
{
    private readonly IRecordsDbContext _db;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;

    public GetStudentByIdQueryHandler(
        IRecordsDbContext db,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null)
    {
        _db = db;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
    }

    public async Task<Result<StudentDetailDto>> HandleAsync(GetStudentByIdQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var student = await _db.Students
            .AsNoTracking()
            .Include(s => s.GuardianLinks)
                .ThenInclude(l => l.Guardian)
            .FirstOrDefaultAsync(s => s.Id == query.StudentId && s.DeletedAt == null, cancellationToken);

        if (student is null)
        {
            return Result<StudentDetailDto>.Failure(Error.NotFound("STUDENT_NOT_FOUND", "Student not found."));
        }

        if (_currentUser is { IsAuthenticated: true } &&
            (string.Equals(_currentUser.Role, "Parent", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(_currentUser.Role, "Student", StringComparison.OrdinalIgnoreCase)))
        {
            var mobile = _currentUser.UserId.HasValue && _userDirectory is not null
                ? await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken)
                : null;
            var isLinked = !string.IsNullOrWhiteSpace(mobile) &&
                           student.GuardianLinks.Any(l => l.Guardian != null && l.Guardian.DeletedAt == null && l.Guardian.Mobile == mobile.Trim());
            if (!isLinked)
            {
                return Result<StudentDetailDto>.Failure(Error.Forbidden("ACCESS_DENIED", "You do not have access to this student's profile."));
            }
        }

        var guardians = student.GuardianLinks
            .Where(l => l.Guardian is not null && l.Guardian.DeletedAt == null)
            .Select(l => new GuardianLinkDto(
                l.GuardianId,
                l.Guardian!.FullName,
                l.Guardian.Mobile,
                l.Relationship,
                l.IsPrimaryContact,
                l.CanPickUp))
            .ToList();

        return Result<StudentDetailDto>.Success(new StudentDetailDto(
            student.Id,
            student.AdmissionNumber,
            student.FirstName,
            student.LastName,
            student.FullName,
            student.DateOfBirth,
            student.Gender,
            student.CurrentClassRoomId,
            student.CurrentSectionId,
            student.RollNumber,
            student.PhotoUrl,
            student.Address,
            student.PreviousSchool,
            student.IsActive,
            guardians));
    }
}

public record GetLinkedChildrenForParentQuery(string Mobile) : IQuery<List<LinkedStudentDto>>;

public class GetLinkedChildrenForParentQueryHandler : IQueryHandler<GetLinkedChildrenForParentQuery, List<LinkedStudentDto>>
{
    private readonly IRecordsDbContext _db;
    private readonly ICurrentUser? _currentUser;
    private readonly IUserDirectory? _userDirectory;

    public GetLinkedChildrenForParentQueryHandler(
        IRecordsDbContext db,
        ICurrentUser? currentUser = null,
        IUserDirectory? userDirectory = null)
    {
        _db = db;
        _currentUser = currentUser;
        _userDirectory = userDirectory;
    }

    public async Task<Result<List<LinkedStudentDto>>> HandleAsync(GetLinkedChildrenForParentQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var cleanMobile = IndianMobileNormalizer.Normalize(query.Mobile);

        // Enforce caller-owned mobile lookup unless caller is SchoolAdmin, Principal, or SuperAdmin
        if (_currentUser is { IsAuthenticated: true } &&
            !string.Equals(_currentUser.Role, "SchoolAdmin", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(_currentUser.Role, "Principal", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(_currentUser.Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
        {
            var userMobile = _currentUser.UserId.HasValue && _userDirectory is not null
                ? await _userDirectory.GetUserMobileAsync(_currentUser.UserId.Value, cancellationToken)
                : null;
            if (string.IsNullOrWhiteSpace(userMobile))
            {
                return Result<List<LinkedStudentDto>>.Success([]);
            }

            var normalizedCallerMobile = IndianMobileNormalizer.Normalize(userMobile);
            if (!string.IsNullOrWhiteSpace(cleanMobile) && !string.Equals(cleanMobile, normalizedCallerMobile, StringComparison.Ordinal))
            {
                return Result<List<LinkedStudentDto>>.Failure(Error.Forbidden("ACCESS_DENIED", "Cannot query linked children for another guardian mobile."));
            }
            cleanMobile = normalizedCallerMobile;
        }

        if (string.IsNullOrWhiteSpace(cleanMobile))
        {
            return Result<List<LinkedStudentDto>>.Success([]);
        }

        // STU-002, STU-003: Match all active guardian rows for this mobile (10-digit or +91) so parent sees all linked children
        var candidates = IndianMobileNormalizer.GetMatchCandidates(cleanMobile);
        var guardianIds = await _db.Guardians
            .AsNoTracking()
            .Where(g => g.DeletedAt == null && candidates.Contains(g.Mobile))
            .Select(g => g.Id)
            .ToListAsync(cancellationToken);

        if (guardianIds.Count == 0)
        {
            return Result<List<LinkedStudentDto>>.Success([]);
        }

        var links = await _db.GuardianStudentLinks
            .AsNoTracking()
            .Include(l => l.Student)
            .Where(l => guardianIds.Contains(l.GuardianId) && l.Student != null && l.Student.DeletedAt == null)
            .OrderBy(l => l.Student!.FirstName)
            .ThenBy(l => l.Student!.LastName)
            .ToListAsync(cancellationToken);

        var distinctLinks = links
            .GroupBy(l => l.StudentId)
            .Select(g => g.OrderByDescending(x => x.IsPrimaryContact).First())
            .ToList();

        var studentIds = distinctLinks.Select(l => l.StudentId).ToList();

        // Check consents
        var consentedStudentIds = await _db.ConsentRecords
            .AsNoTracking()
            .Where(c => studentIds.Contains(c.StudentId) && guardianIds.Contains(c.GuardianId) && c.Purpose == "ServiceDelivery" && c.IsGranted)
            .Select(c => c.StudentId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var result = distinctLinks.Select(l => new LinkedStudentDto(
            l.StudentId,
            l.Student!.AdmissionNumber,
            l.Student.FullName,
            l.Student.CurrentClassRoomId,
            l.Student.CurrentSectionId,
            l.Student.RollNumber,
            l.Relationship,
            l.IsPrimaryContact,
            consentedStudentIds.Contains(l.StudentId))).ToList();

        return Result<List<LinkedStudentDto>>.Success(result);
    }
}
