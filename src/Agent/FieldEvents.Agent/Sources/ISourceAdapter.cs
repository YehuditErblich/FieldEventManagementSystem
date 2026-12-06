using System.Text.Json;
using FieldEvents.Agent.Ingestion;

namespace FieldEvents.Agent.Sources;

/// <summary>Converts the body a source sends into the Agent format. One implementation per source format.</summary>
public interface ISourceAdapter
{
    SourceEvent Adapt(JsonElement body);
}
