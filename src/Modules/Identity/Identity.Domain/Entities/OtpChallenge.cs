using System.Security.Cryptography;
using System.Text;
using School.SharedKernel.Primitives;

namespace School.Identity.Domain.Entities;

public class OtpChallenge : Entity
{
    public string Mobile { get; set; } = string.Empty;
    public string OtpHash { get; set; } = string.Empty;
    public string Salt { get; set; } = string.Empty;
    public int Attempts { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? VerifiedAt { get; set; }
    public string IpAddress { get; set; } = string.Empty;

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;
    public bool IsLockedOut(int maxAttempts = 5) => Attempts >= maxAttempts;
    public bool IsVerified => VerifiedAt.HasValue;

    public static string ComputeHash(string otp, string salt, string secretKey)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secretKey + salt);
        using var hmac = new HMACSHA256(keyBytes);
        var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(otp));
        return Convert.ToHexString(hashBytes);
    }

    public bool Verify(string inputOtp, string secretKey, DateTimeOffset now, int maxAttempts = 5)
    {
        if (IsExpired(now) || IsLockedOut(maxAttempts) || IsVerified)
        {
            return false;
        }

        Attempts++;
        var computedHash = ComputeHash(inputOtp, Salt, secretKey);

        if (CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(OtpHash),
            Encoding.UTF8.GetBytes(computedHash)))
        {
            VerifiedAt = now;
            UpdatedAt = now;
            return true;
        }

        UpdatedAt = now;
        return false;
    }
}
