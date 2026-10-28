namespace School.SharedKernel.MultiTenancy;

public interface ITenantOwned
{
    Guid TenantId { get; set; }
}
