namespace School.SharedKernel.MultiTenancy;

public class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public bool HasTenant => TenantId.HasValue && TenantId.Value != Guid.Empty;

    public void SetTenantId(Guid tenantId)
    {
        if (TenantId.HasValue && TenantId.Value != tenantId)
        {
            throw new InvalidOperationException($"Tenant context already initialized with {TenantId.Value}, cannot overwrite with {tenantId}.");
        }

        TenantId = tenantId;
    }

    public void Clear()
    {
        TenantId = null;
    }
}
