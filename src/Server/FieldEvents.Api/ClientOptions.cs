using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Api;

public sealed class ClientOptions
{
    public const string SectionName = "Client";

    /// <summary>The Angular origin; the only origin allowed by CORS.</summary>
    [Required]
    [Url]
    public string Origin { get; init; } = string.Empty;
}
