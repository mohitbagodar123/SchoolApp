namespace School.Tenancy.Domain.Events;

public record ImportJobCommittedDomainEvent(
    Guid TenantId,
    Guid ImportJobId,
    string ImportType,
    int TotalRows);
