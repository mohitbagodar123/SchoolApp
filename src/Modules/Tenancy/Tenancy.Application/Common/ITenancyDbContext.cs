using Microsoft.EntityFrameworkCore;
using SchoolEntity = School.Tenancy.Domain.Entities.School;
using School.Tenancy.Domain.Entities;

namespace School.Tenancy.Application.Common;

public interface ITenancyDbContext
{
    DbSet<SchoolEntity> Schools { get; }
    DbSet<SchoolPayment> SchoolPayments { get; }
    DbSet<AcademicYear> AcademicYears { get; }
    DbSet<AcademicTerm> AcademicTerms { get; }
    DbSet<ClassRoom> ClassRooms { get; }
    DbSet<Section> Sections { get; }
    DbSet<Subject> Subjects { get; }
    DbSet<ClassSubject> ClassSubjects { get; }
    DbSet<SchoolSettings> SchoolSettings { get; }
    DbSet<ImportJob> ImportJobs { get; }
    DbSet<ImportRowError> ImportRowErrors { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
