using School.Tenancy.Domain.Entities;

namespace School.Tenancy.Application.Common;

public record ParsedRecord(
    int RowNumber,
    Dictionary<string, string> Data);

public record CsvParseResult(
    int TotalRows,
    List<ParsedRecord> ValidRecords,
    List<ImportRowError> Errors);

public interface ICsvImportParser
{
    Task<CsvParseResult> ParseAndValidateAsync(
        Stream csvStream,
        string importType,
        Guid tenantId,
        Guid importJobId,
        CancellationToken cancellationToken = default);
}
