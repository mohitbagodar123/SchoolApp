namespace School.SharedKernel.MultiTenancy;

public interface ITenantContext
{
    Guid? TenantId { get; }
    bool HasTenant => TenantId.HasValue;
}

public interface ISystemScope : IDisposable
{
    bool IsActive { get; }
    string Reason { get; }
    IDisposable Begin(string reason);
}
