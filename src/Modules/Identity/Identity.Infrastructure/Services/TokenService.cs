using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using School.Identity.Application.Common;
using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;

namespace School.Identity.Infrastructure.Services;

public class TokenService : ITokenService
{
    private readonly IConfiguration _configuration;
    private readonly SymmetricSecurityKey _signingKey;
    private readonly string _issuer;
    private readonly string _audience;

    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
        _issuer = _configuration["Jwt:Issuer"] ?? "https://vidyalaya.local";
        _audience = _configuration["Jwt:Audience"] ?? "https://vidyalaya.local";

        var secret = _configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be configured with at least 32 characters.");
        }
        _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }

    public TokenResponse GenerateTokens(User user, Membership membership, DeviceSession deviceSession)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(membership);
        ArgumentNullException.ThrowIfNull(deviceSession);

        var tokenHandler = new JwtSecurityTokenHandler();
        var rawMinutes = int.TryParse(_configuration["Jwt:AccessTokenMinutes"], out var mins) ? mins : 15;
        var expiresMinutes = Math.Clamp(rawMinutes, 1, 60);
        var expiresAt = DateTime.UtcNow.AddMinutes(expiresMinutes);

        // Claims per AUTH-005: sub, sid, role, mid, dev, ver (NO PII!)
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("sid", membership.TenantId.ToString()),
            new("role", membership.Role),
            new("mid", membership.Id.ToString()),
            new("dev", deviceSession.Id.ToString()),
            new("ver", user.PermissionVersion.ToString())
        };

        if (user.IsSuperAdmin)
        {
            claims.Add(new Claim("superadmin", "true"));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expiresAt,
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        var accessToken = tokenHandler.WriteToken(token);
        var refreshToken = GenerateOpaqueRefreshToken();

        return new TokenResponse(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiresInSeconds: expiresMinutes * 60);
    }

    public string GenerateOpaqueRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(32); // 256 bits
        return Convert.ToBase64String(randomBytes)
            .Replace("+", "-", StringComparison.Ordinal)
            .Replace("/", "_", StringComparison.Ordinal)
            .TrimEnd('=');
    }

    public string HashRefreshToken(string refreshToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToHexString(bytes);
    }
}
