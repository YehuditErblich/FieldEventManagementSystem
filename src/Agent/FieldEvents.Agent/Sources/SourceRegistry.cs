using FieldEvents.Hosting;
using Microsoft.Extensions.Options;

namespace FieldEvents.Agent.Sources;

/// <summary>Answers two questions about sources: who sent this key, and how to read that source's body.</summary>
public sealed class SourceRegistry(IOptions<SourcesOptions> options)
{
    private static readonly DirectFormatAdapter DirectFormat = new();

    private readonly Dictionary<string, SourceRegistration> _sources = options.Value.Registered;

    /// <summary>Returns the id of the source that owns the key, or null when no source does.</summary>
    public string? FindSourceByKey(string providedKey)
    {
        string? match = null;

        // Check every source, so the response time does not reveal which source a key belongs to.
        foreach (var (sourceId, registration) in _sources)
        {
            if (ApiKeys.Matches(providedKey, Convert.FromBase64String(registration.KeyHash)))
            {
                match = sourceId;
            }
        }

        return match;
    }

    public ISourceAdapter AdapterFor(string sourceId) =>
        _sources[sourceId].FieldMapping is { } mapping ? new FieldMappingAdapter(mapping) : DirectFormat;
}
