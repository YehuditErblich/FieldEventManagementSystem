using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace FieldEvents.Infrastructure.Security;

/// <summary>
/// AES-GCM encryption for sensitive fields at rest. Output is Base64 of nonce | tag | ciphertext; a fresh random nonce
/// per value, and the tag makes any change to the stored value fail on decrypt instead of returning wrong data.
/// </summary>
public sealed class AesGcmEncryptor
{
    private const int KeySizeBytes = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _key;

    public AesGcmEncryptor(IOptions<EncryptionOptions> options)
    {
        _key = Convert.FromBase64String(options.Value.Key);
        if (_key.Length != KeySizeBytes)
        {
            throw new InvalidOperationException($"Encryption:Key must be {KeySizeBytes} bytes (Base64).");
        }
    }

    public string Encrypt(string plainText)
    {
        var plain = Encoding.UTF8.GetBytes(plainText);
        var output = new byte[NonceSize + TagSize + plain.Length];
        var nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plain, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize));
        return Convert.ToBase64String(output);
    }

    public string Decrypt(string cipherText)
    {
        var input = Convert.FromBase64String(cipherText);
        var plain = new byte[input.Length - NonceSize - TagSize];

        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(input.AsSpan(0, NonceSize), input.AsSpan(NonceSize + TagSize), input.AsSpan(NonceSize, TagSize), plain);
        return Encoding.UTF8.GetString(plain);
    }
}
