using System.Text.Json;
using School.SharedKernel.MultiTenancy;
using School.Tenancy.Contracts;

namespace School.Host.Api.Middleware;

public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, TenantContext tenantContext, ITenantService tenantService)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(tenantContext);
        ArgumentNullException.ThrowIfNull(tenantService);

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var sidClaim = context.User.FindFirst("sid")?.Value;
            if (Guid.TryParse(sidClaim, out var tenantId) && tenantId != Guid.Empty)
            {
                tenantContext.SetTenantId(tenantId);

                // PLT-002: Block suspended tenants except platform, auth, health, dev, and data export routes
                var path = context.Request.Path;
                var isExempt = path.StartsWithSegments("/api/v1/platform", StringComparison.OrdinalIgnoreCase) ||
                               path.StartsWithSegments("/api/v1/auth", StringComparison.OrdinalIgnoreCase) ||
                               path.StartsWithSegments("/api/v1/health", StringComparison.OrdinalIgnoreCase) ||
                               path.StartsWithSegments("/api/v1/dev", StringComparison.OrdinalIgnoreCase) ||
                               (path.Value?.EndsWith("/export", StringComparison.OrdinalIgnoreCase) ?? false);

                if (!isExempt && !await tenantService.IsTenantActiveAsync(tenantId, context.RequestAborted).ConfigureAwait(false))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/problem+json";
                    var payload = JsonSerializer.Serialize(new
                    {
                        type = "https://tools.ietf.org/html/rfc7807",
                        title = "TENANT_SUSPENDED",
                        status = StatusCodes.Status403Forbidden,
                        detail = "This school account has been suspended. Please contact platform support.",
                        code = "TENANT_SUSPENDED"
                    });
                    await context.Response.WriteAsync(payload, context.RequestAborted).ConfigureAwait(false);
                    return;
                }
            }
        }

        await _next(context).ConfigureAwait(false);
    }
}
