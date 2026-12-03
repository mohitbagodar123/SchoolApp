using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace School.Host.Api.Middleware;

public sealed class PlatformIpAllowlistMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IReadOnlyList<System.Net.IPNetwork> _allowedNetworks;
    private readonly ILogger<PlatformIpAllowlistMiddleware> _logger;

    public PlatformIpAllowlistMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<PlatformIpAllowlistMiddleware> logger)
    {
        _next = next;
        _logger = logger;

        var rawCidrs = configuration.GetSection("PlatformSecurity:AllowedCidrs").Get<string[]>() ?? [];
        var networks = new List<System.Net.IPNetwork>();

        foreach (var entry in rawCidrs)
        {
            if (string.IsNullOrWhiteSpace(entry)) continue;

            var trimmed = entry.Trim();
            if (System.Net.IPNetwork.TryParse(trimmed, out var network))
            {
                networks.Add(network);
            }
            else if (IPAddress.TryParse(trimmed, out var singleIp))
            {
                var prefix = singleIp.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128;
                networks.Add(new System.Net.IPNetwork(singleIp, prefix));
            }
        }

        _allowedNetworks = networks;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (_allowedNetworks.Count == 0 || !IsProtectedPlatformRoute(context.Request.Path))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var remoteIp = context.Connection.RemoteIpAddress;
        if (remoteIp is not null && IsAllowed(remoteIp))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        _logger.LogWarning("Blocked platform route request from unauthorized IP to {Path}", context.Request.Path);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "PLATFORM_IP_FORBIDDEN",
            Detail = "Access to platform administration endpoints is restricted by IP allowlist."
        }).ConfigureAwait(false);
    }

    private bool IsAllowed(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        foreach (var network in _allowedNetworks)
        {
            if (network.Contains(ip))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsProtectedPlatformRoute(PathString path) =>
        path.StartsWithSegments("/api/v1/platform", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/api/v1/auth/mfa", StringComparison.OrdinalIgnoreCase);
}
