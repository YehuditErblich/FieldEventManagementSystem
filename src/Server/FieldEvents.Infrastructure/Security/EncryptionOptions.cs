using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Infrastructure.Security;

public sealed class EncryptionOptions
{
    public const string SectionName = "Encryption";

    /// <summary>Base64 of a 256-bit AES key, from the secrets file.</summary>
    [Required]
    public string Key { get; init; } = string.Empty;
}
