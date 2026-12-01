using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using School.Records.Application.Common;

namespace School.Records.Infrastructure.Services;

public class AesSensitiveDataEncryptor : ISensitiveDataEncryptor
{
    private readonly byte[] _key;

    public AesSensitiveDataEncryptor(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _key = SHA256.HashData(Encoding.UTF8.GetBytes(key));
    }

    public AesSensitiveDataEncryptor(IConfiguration configuration)
        : this(configuration?["Security:EncryptionKey"]
               ?? throw new InvalidOperationException("Security:EncryptionKey must be configured."))
    {
    }

    public string Encrypt(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            return string.Empty;
        }

        var nonce = RandomNumberGenerator.GetBytes(12); // 96-bit nonce for GCM
        var tag = new byte[16]; // 128-bit authentication tag
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = new byte[plainBytes.Length];

        using var aesGcm = new AesGcm(_key, 16);
        aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag);

        // Format: Nonce(12) + Tag(16) + CipherText
        var result = new byte[nonce.Length + tag.Length + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, nonce.Length);
        Buffer.BlockCopy(tag, 0, result, nonce.Length, tag.Length);
        Buffer.BlockCopy(cipherBytes, 0, result, nonce.Length + tag.Length, cipherBytes.Length);

        return Convert.ToBase64String(result);
    }

    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText))
        {
            return string.Empty;
        }

        var fullBytes = Convert.FromBase64String(cipherText);
        if (fullBytes.Length < 28) // 12 nonce + 16 tag
        {
            throw new CryptographicException("Ciphertext payload is too short for AES-GCM.");
        }

        var nonce = new byte[12];
        var tag = new byte[16];
        var cipherBytes = new byte[fullBytes.Length - 28];

        Buffer.BlockCopy(fullBytes, 0, nonce, 0, 12);
        Buffer.BlockCopy(fullBytes, 12, tag, 0, 16);
        Buffer.BlockCopy(fullBytes, 28, cipherBytes, 0, cipherBytes.Length);

        var plainBytes = new byte[cipherBytes.Length];
        using var aesGcm = new AesGcm(_key, 16);
        aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }
}
