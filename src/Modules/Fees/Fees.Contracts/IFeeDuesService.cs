namespace School.Fees.Contracts;

public record StudentFeeDuesDto(
    Guid StudentId,
    decimal PendingAmount,
    int UnpaidInvoiceCount);

public interface IFeeDuesService
{
    Task<Dictionary<Guid, StudentFeeDuesDto>> GetPendingDuesByStudentIdsAsync(
        Guid tenantId,
        IEnumerable<Guid> studentIds,
        CancellationToken cancellationToken = default);
}
