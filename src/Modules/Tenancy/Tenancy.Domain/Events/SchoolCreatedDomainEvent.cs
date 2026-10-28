namespace School.Tenancy.Domain.Events;

public record SchoolCreatedDomainEvent(
    Guid SchoolId,
    string SchoolName,
    string SchoolCode,
    string AdminEmail,
    string AdminMobile);
