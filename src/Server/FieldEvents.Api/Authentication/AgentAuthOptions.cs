using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Api.Authentication;

public sealed class AgentAuthOptions
{
    public const string SectionName = "AgentAuth";

    [Required]
    [MinLength(32)]
    public string ApiKey { get; init; } = string.Empty;
}
