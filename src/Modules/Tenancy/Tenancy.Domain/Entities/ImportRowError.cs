using School.SharedKernel.Primitives;

namespace School.Tenancy.Domain.Entities;

public class ImportRowError : TenantEntity
{
    public Guid ImportJobId { get; set; }
    public int RowNumber { get; set; }
    public string ColumnName { get; set; } = string.Empty;
    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string? RawValue { get; set; }

    public ImportJob? ImportJob { get; set; }
}
