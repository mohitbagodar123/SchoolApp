using School.Tenancy.Contracts.DTOs;

namespace School.Tenancy.Contracts;

public interface ITenantService
{
    Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<SchoolDto?> GetSchoolByIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<List<SchoolDto>> GetAllSchoolsAsync(CancellationToken cancellationToken = default);
    Task<bool> UpdateSchoolLimitsAsync(Guid schoolId, int? maxStudents, CancellationToken cancellationToken = default);
    Task<bool> SuspendSchoolAsync(Guid schoolId, string reason, CancellationToken cancellationToken = default);
    Task<bool> ReactivateSchoolAsync(Guid schoolId, CancellationToken cancellationToken = default);
    Task<bool> UpdateSchoolBillingAsync(
        Guid schoolId,
        string paymentMode,
        string paymentStatus,
        string subscriptionPlan,
        string billingCycle,
        decimal subscriptionAmount,
        DateOnly? lastPaymentDate,
        DateOnly? nextDueDate,
        string? paymentReference,
        string? billingNotes,
        CancellationToken cancellationToken = default) => Task.FromResult(false);
    Task<SchoolPaymentDto?> RecordSchoolPaymentAsync(
        Guid schoolId,
        decimal amount,
        string paymentMode,
        string paymentStatus,
        DateOnly paidOn,
        string? periodLabel,
        string? referenceNumber,
        string? notes,
        Guid? recordedByUserId,
        DateOnly? nextDueDate = null,
        CancellationToken cancellationToken = default) => Task.FromResult<SchoolPaymentDto?>(null);
    Task<List<SchoolPaymentDto>> GetSchoolPaymentsAsync(Guid schoolId, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<SchoolPaymentDto>());
}
