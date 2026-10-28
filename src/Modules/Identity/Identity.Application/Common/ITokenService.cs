using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;

namespace School.Identity.Application.Common;

public interface ITokenService
{
    TokenResponse GenerateTokens(User user, Membership membership, DeviceSession deviceSession);
    string HashRefreshToken(string refreshToken);
    string GenerateOpaqueRefreshToken();
}
