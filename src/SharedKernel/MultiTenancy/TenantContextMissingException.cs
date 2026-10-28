namespace School.SharedKernel.MultiTenancy;

public class TenantContextMissingException : Exception
{
    public TenantContextMissingException()
        : base("Tenant context is required but was not resolved for this operation.")
    {
    }

    public TenantContextMissingException(string message)
        : base(message)
    {
    }

    public TenantContextMissingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
