using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class ImportJob : TenantEntity
{
    public string Type { get; set; } = "Students"; // Students, Staff, Guardians
    public string Status { get; set; } = "Uploaded"; // Uploaded, Validating, DryRunCompleted, DryRunFailed, Importing, Completed, Failed
    public string FileName { get; set; } = string.Empty;
    public int TotalRows { get; set; }
    public int ProcessedRows { get; set; }
    public int SuccessRows { get; set; }
    public int ErrorRows { get; set; }
    public bool IsDryRun { get; set; } = true;
    public string? ParsedRowsJson { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public ICollection<ImportRowError> Errors { get; set; } = new List<ImportRowError>();

    public void MarkValidating()
    {
        Status = "Validating";
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkDryRunCompleted(int totalRows, int successRows, int errorRows)
    {
        Status = errorRows == 0 ? "DryRunCompleted" : "DryRunFailed";
        TotalRows = totalRows;
        ProcessedRows = totalRows;
        SuccessRows = successRows;
        ErrorRows = errorRows;
        CompletedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkImportCompleted(int totalRows, int successRows, int errorRows)
    {
        Status = errorRows == 0 ? "Completed" : "Failed";
        TotalRows = totalRows;
        ProcessedRows = totalRows;
        SuccessRows = successRows;
        ErrorRows = errorRows;
        CompletedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
