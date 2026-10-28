using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using School.Identity.Contracts;

namespace School.Identity.Infrastructure.Services;

public class CurrentUser : ICurrentUser, IPermissionChecker
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public Guid? UserId
    {
        get
        {
            var claim = User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public Guid? TenantId
    {
        get
        {
            var claim = User?.FindFirst("sid")?.Value;
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public string? Role => User?.FindFirst("role")?.Value ?? User?.FindFirst(ClaimTypes.Role)?.Value;

    public Guid? MembershipId
    {
        get
        {
            var claim = User?.FindFirst("mid")?.Value;
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public Guid? DeviceId
    {
        get
        {
            var claim = User?.FindFirst("dev")?.Value;
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public int? PermissionVersion
    {
        get
        {
            var claim = User?.FindFirst("ver")?.Value;
            return int.TryParse(claim, out var ver) ? ver : null;
        }
    }

    public bool HasPermission(string role, string permission) => Permissions.IsGranted(role, permission);

    public bool HasPermission(string permission)
    {
        var role = Role;
        return !string.IsNullOrEmpty(role) && Permissions.IsGranted(role, permission);
    }
}
