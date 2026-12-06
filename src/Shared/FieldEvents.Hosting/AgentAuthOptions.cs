using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Hosting;

public sealed class AgentAuthOptions
{
    public const string SectionName = "AgentAuth";

    [Required]
    [MinLength(32)]
    public string ApiKey { get; init; } = string.Empty;
}
