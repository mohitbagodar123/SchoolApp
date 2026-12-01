using System.Security.Cryptography;
using School.Identity.Application.Common;

namespace School.Identity.Infrastructure.Services;

public class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int LegacyIterations = 100_000;
    private const int CurrentIterations = 210_000;
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA512;

    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, CurrentIterations, Algorithm, KeySize);

        return $"v2.{Convert.ToHexString(salt)}.{Convert.ToHexString(hash)}";
    }

    public bool VerifyPassword(string password, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        var parts = passwordHash.Split('.');
        int iterations;
        string saltHex;
        string hashHex;

        if (parts.Length == 3 && parts[0] == "v2")
        {
            iterations = CurrentIterations;
            saltHex = parts[1];
            hashHex = parts[2];
        }
        else if (parts.Length == 2)
        {
            iterations = LegacyIterations;
            saltHex = parts[0];
            hashHex = parts[1];
        }
        else
        {
            return false;
        }

        try
        {
            var salt = Convert.FromHexString(saltHex);
            var expectedHash = Convert.FromHexString(hashHex);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, Algorithm, expectedHash.Length);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
