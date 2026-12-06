using System.Security.Cryptography;
using FieldEvents.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Shouldly;

namespace FieldEvents.UnitTests.Security;

public sealed class AesGcmEncryptorTests
{
    private readonly AesGcmEncryptor _encryptor = Create(RandomNumberGenerator.GetBytes(32));

    [Fact]
    public void Decrypt_EncryptedValue_ReturnsOriginal()
    {
        var cipherText = _encryptor.Encrypt("BNcRdreALRFXTkOOUHK1EtK2wtaz5Ry4YfYCA_0QTpQ");

        _encryptor.Decrypt(cipherText).ShouldBe("BNcRdreALRFXTkOOUHK1EtK2wtaz5Ry4YfYCA_0QTpQ");
    }

    [Fact]
    public void Encrypt_SameValueTwice_ProducesDifferentCipherTexts()
    {
        _encryptor.Encrypt("auth-secret").ShouldNotBe(_encryptor.Encrypt("auth-secret"));
    }

    [Fact]
    public void Decrypt_TamperedCipherText_Throws()
    {
        var bytes = Convert.FromBase64String(_encryptor.Encrypt("auth-secret"));
        bytes[^1] ^= 1;

        Should.Throw<AuthenticationTagMismatchException>(() => _encryptor.Decrypt(Convert.ToBase64String(bytes)));
    }

    [Fact]
    public void Decrypt_WithAnotherKey_Throws()
    {
        var cipherText = _encryptor.Encrypt("auth-secret");
        var otherEncryptor = Create(RandomNumberGenerator.GetBytes(32));

        Should.Throw<AuthenticationTagMismatchException>(() => otherEncryptor.Decrypt(cipherText));
    }

    [Fact]
    public void Constructor_KeyOfWrongLength_Throws()
    {
        Should.Throw<InvalidOperationException>(() => Create(new byte[16]));
    }

    private static AesGcmEncryptor Create(byte[] key) =>
        new(Options.Create(new EncryptionOptions { Key = Convert.ToBase64String(key) }));
}
