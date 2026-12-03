using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using School.Records.Application.Common;
using School.SharedKernel.CQRS;
using School.SharedKernel.MultiTenancy;
using School.SharedKernel.Primitives;

namespace School.Records.Application.Queries.Students;

public record ExportUdiseStudentsQuery(
    Guid? ClassRoomId = null,
    bool IncludeInactive = false) : IQuery<(byte[] CsvBytes, string FileName)>;

public class ExportUdiseStudentsQueryHandler : IQueryHandler<ExportUdiseStudentsQuery, (byte[] CsvBytes, string FileName)>
{
    private readonly IRecordsDbContext _db;
    private readonly ITenantContext _tenantContext;

    public ExportUdiseStudentsQueryHandler(IRecordsDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<Result<(byte[] CsvBytes, string FileName)>> HandleAsync(
        ExportUdiseStudentsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_tenantContext.TenantId.HasValue || _tenantContext.TenantId.Value == Guid.Empty)
        {
            return Result<(byte[] CsvBytes, string FileName)>.Failure(Error.Unauthorized("TENANT_REQUIRED", "Tenant context is required."));
        }

        var tenantId = _tenantContext.TenantId.Value;
        var q = _db.Students
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(s => s.GuardianLinks)
            .ThenInclude(l => l.Guardian)
            .Include(s => s.SensitiveInfo)
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null);

        if (!query.IncludeInactive)
        {
            q = q.Where(s => s.IsActive);
        }

        if (query.ClassRoomId.HasValue && query.ClassRoomId.Value != Guid.Empty)
        {
            q = q.Where(s => s.CurrentClassRoomId == query.ClassRoomId.Value);
        }

        var students = await q
            .OrderBy(s => s.AdmissionNumber)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("AdmissionNumber,StudentName,Gender,DateOfBirth,ClassRoomId,SectionId,RollNumber,PrimaryGuardianName,GuardianRelation,GuardianMobile,Address,PreviousSchool,GovtIdMasked,Status");

        foreach (var s in students)
        {
            var primaryLink = s.GuardianLinks.OrderByDescending(l => l.IsPrimaryContact).FirstOrDefault();
            var guardianName = primaryLink?.Guardian?.FullName ?? string.Empty;
            var guardianRelation = primaryLink?.Relationship ?? string.Empty;
            var guardianMobile = primaryLink?.Guardian?.Mobile ?? string.Empty;

            sb.Append(EscapeCsv(s.AdmissionNumber)).Append(',')
              .Append(EscapeCsv(s.FullName)).Append(',')
              .Append(EscapeCsv(s.Gender)).Append(',')
              .Append(EscapeCsv(s.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))).Append(',')
              .Append(EscapeCsv(s.CurrentClassRoomId.ToString())).Append(',')
              .Append(EscapeCsv(s.CurrentSectionId.ToString())).Append(',')
              .Append(EscapeCsv(s.RollNumber ?? string.Empty)).Append(',')
              .Append(EscapeCsv(guardianName)).Append(',')
              .Append(EscapeCsv(guardianRelation)).Append(',')
              .Append(EscapeCsv(guardianMobile)).Append(',')
              .Append(EscapeCsv(s.Address ?? string.Empty)).Append(',')
              .Append(EscapeCsv(s.PreviousSchool ?? string.Empty)).Append(',')
              .Append(EscapeCsv(s.SensitiveInfo?.GovtIdMasked ?? string.Empty)).Append(',')
              .AppendLine(EscapeCsv(s.IsActive ? "Active" : "Inactive"));
        }

        var fileName = $"udise-dcf-students-{DateTime.UtcNow:yyyyMMdd}.csv";
        return Result<(byte[] CsvBytes, string FileName)>.Success((Encoding.UTF8.GetBytes(sb.ToString()), fileName));
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Neutralize spreadsheet formula injection (=, +, -, @)
        var sanitized = value[0] is '=' or '+' or '-' or '@'
            ? $"'{value}"
            : value;

        if (sanitized.Contains('"') || sanitized.Contains(',') || sanitized.Contains('\n') || sanitized.Contains('\r'))
        {
            return $"\"{sanitized.Replace("\"", "\"\"")}\"";
        }

        return sanitized;
    }
}
