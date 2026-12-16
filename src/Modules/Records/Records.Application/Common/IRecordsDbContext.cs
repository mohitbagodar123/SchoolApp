using Microsoft.EntityFrameworkCore;
using School.Records.Domain.Entities;

namespace School.Records.Application.Common;

public interface IRecordsDbContext
{
    DbSet<Student> Students { get; }
    DbSet<Guardian> Guardians { get; }
    DbSet<GuardianStudentLink> GuardianStudentLinks { get; }
    DbSet<StudentEnrollment> StudentEnrollments { get; }
    DbSet<StudentElective> StudentElectives { get; }
    DbSet<StudentSensitiveInfo> StudentSensitiveInfos { get; }
    DbSet<ConsentRecord> ConsentRecords { get; }
    DbSet<Staff> Staff { get; }
    DbSet<TeachingAssignment> TeachingAssignments { get; }
    DbSet<PromotionBatch> PromotionBatches { get; }
    DbSet<PromotionDecision> PromotionDecisions { get; }
    DbSet<CertificateIssuance> CertificateIssuances { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
