using School.Identity.Contracts.DTOs;
using School.Identity.Domain.Entities;

namespace School.Identity.Application.Common;

public record MfaChallengePayload(Guid UserId, string DeviceName, string Platform);

public interface ITokenService
{
    TokenResponse GenerateTokens(User user, Membership membership, DeviceSession deviceSession);
    string GenerateMfaChallengeToken(Guid userId, string deviceName, string platform);
    MfaChallengePayload? ValidateMfaChallengeToken(string token);
    string HashRefreshToken(string refreshToken);
    string GenerateOpaqueRefreshToken();
}
