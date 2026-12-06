using System.Text.Json;
using FieldEvents.Agent.Ingestion;

namespace FieldEvents.Agent.Sources;

/// <summary>For sources registered with a declarative field mapping. Skeleton - see docs/architecture.md.</summary>
public sealed class FieldMappingAdapter(IReadOnlyDictionary<string, string> fieldMapping) : ISourceAdapter
{
    public IReadOnlyDictionary<string, string> FieldMapping { get; } = fieldMapping;

    public SourceEvent Adapt(JsonElement body) =>
        throw new NotImplementedException("Field mapping is a skeleton - see docs/architecture.md.");
}
