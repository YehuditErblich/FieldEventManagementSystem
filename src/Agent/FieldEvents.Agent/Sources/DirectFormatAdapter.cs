using System.Text.Json;
using FieldEvents.Agent.Ingestion;

namespace FieldEvents.Agent.Sources;

/// <summary>For sources that already send the Agent format.</summary>
public sealed class DirectFormatAdapter : ISourceAdapter
{
    public SourceEvent Adapt(JsonElement body) =>
        body.Deserialize<SourceEvent>(JsonSerializerOptions.Web)
        ?? throw new JsonException("The body is empty.");
}
