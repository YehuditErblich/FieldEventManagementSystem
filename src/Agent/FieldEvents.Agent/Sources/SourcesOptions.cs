using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Agent.Sources;

/// <summary>The external sources allowed to report events, keyed by source id.</summary>
public sealed class SourcesOptions
{
    public const string SectionName = "Sources";

    [Required]
    [MinLength(1)]
    public Dictionary<string, SourceRegistration> Registered { get; init; } = [];
}
