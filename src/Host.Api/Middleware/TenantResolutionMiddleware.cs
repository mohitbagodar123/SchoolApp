using School.SharedKernel.MultiTenancy;

namespace School.Host.Api.Middleware;

public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, TenantContext tenantContext)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(tenantContext);

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var sidClaim = context.User.FindFirst("sid")?.Value;
            if (Guid.TryParse(sidClaim, out var tenantId) && tenantId != Guid.Empty)
            {
                tenantContext.SetTenantId(tenantId);
            }
        }

        await _next(context).ConfigureAwait(false);
    }
}
