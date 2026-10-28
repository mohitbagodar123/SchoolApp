namespace School.Records.Application.Common;

public interface ISensitiveDataEncryptor
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}
