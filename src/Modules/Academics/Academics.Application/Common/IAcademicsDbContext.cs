using Microsoft.EntityFrameworkCore;
using School.Academics.Domain.Entities;

namespace School.Academics.Application.Common;

public interface IAcademicsDbContext
{
    DbSet<GradeScale> GradeScales { get; }
    DbSet<Exam> Exams { get; }
    DbSet<ExamSubject> ExamSubjects { get; }
    DbSet<MarkSheet> MarkSheets { get; }
    DbSet<MarkEntry> MarkEntries { get; }
    DbSet<MarkEntryVersion> MarkEntryVersions { get; }
    DbSet<ReportCard> ReportCards { get; }
    DbSet<HomeworkAssignment> HomeworkAssignments { get; }
    DbSet<HomeworkCompletion> HomeworkCompletions { get; }
    DbSet<TimetableSlot> TimetableSlots { get; }
    DbSet<TimetableScheduleProfile> TimetableScheduleProfiles { get; }
    DbSet<TeacherSubstitution> TeacherSubstitutions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
