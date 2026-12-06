using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Application.Notifications;

/// <summary>VAPID keys identify this Server to the browsers' push services. Both keys come from the secrets file.</summary>
public sealed class VapidOptions
{
    public const string SectionName = "Vapid";

    /// <summary>Base64url public key; the browser needs it to subscribe.</summary>
    [Required]
    public string PublicKey { get; init; } = string.Empty;

    [Required]
    public string PrivateKey { get; init; } = string.Empty;

    /// <summary>Contact the push services may use: a <c>mailto:</c> or <c>https:</c> URL.</summary>
    [Required]
    public string Subject { get; init; } = string.Empty;
}
