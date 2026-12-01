using Microsoft.EntityFrameworkCore;
using School.Records.Application.Common;
using School.Records.Contracts.DTOs;
using School.SharedKernel.CQRS;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Queries.Students;

public record SearchStudentsQuery(
    string? SearchTerm,
    Guid? ClassRoomId,
    Guid? SectionId,
    int Page = 1,
    int PageSize = 50) : IQuery<List<StudentSummaryDto>>;

public class SearchStudentsQueryHandler : IQueryHandler<SearchStudentsQuery, List<StudentSummaryDto>>
{
    private readonly IRecordsDbContext _db;

    public SearchStudentsQueryHandler(IRecordsDbContext db)
    {
        _db = db;
    }

    public async Task<Result<List<StudentSummaryDto>>> HandleAsync(SearchStudentsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var dbQuery = _db.Students.AsNoTracking().Where(s => s.IsActive && s.DeletedAt == null);

        if (query.ClassRoomId.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.CurrentClassRoomId == query.ClassRoomId.Value);
        }

        if (query.SectionId.HasValue)
        {
            dbQuery = dbQuery.Where(s => s.CurrentSectionId == query.SectionId.Value);
        }

        // Fast search per STU-006 (admission number, first name, last name, roll number)
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim();
            var upperTerm = term.ToUpperInvariant();
            dbQuery = dbQuery.Where(s =>
                s.AdmissionNumber.ToUpper().Contains(upperTerm) ||
                s.FirstName.ToUpper().Contains(upperTerm) ||
                s.LastName.ToUpper().Contains(upperTerm) ||
                s.RollNumber == term);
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

    public GetStudentByIdQueryHandler(IRecordsDbContext db)
    {
        _db = db;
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

    public GetLinkedChildrenForParentQueryHandler(IRecordsDbContext db)
    {
        _db = db;
    }

    public async Task<Result<List<LinkedStudentDto>>> HandleAsync(GetLinkedChildrenForParentQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var cleanMobile = query.Mobile.Trim().Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);

        // STU-002, STU-003: Match guardian by mobile so parent sees all linked children
        var guardian = await _db.Guardians
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Mobile == cleanMobile && g.DeletedAt == null, cancellationToken);

        if (guardian is null)
        {
            return Result<List<LinkedStudentDto>>.Success([]);
        }

        var links = await _db.GuardianStudentLinks
            .AsNoTracking()
            .Include(l => l.Student)
            .Where(l => l.GuardianId == guardian.Id && l.Student != null && l.Student.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var studentIds = links.Select(l => l.StudentId).ToList();

        // Check consents
        var consentedStudentIds = await _db.ConsentRecords
            .AsNoTracking()
            .Where(c => studentIds.Contains(c.StudentId) && c.GuardianId == guardian.Id && c.Purpose == "ServiceDelivery" && c.IsGranted)
            .Select(c => c.StudentId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var result = links.Select(l => new LinkedStudentDto(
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
