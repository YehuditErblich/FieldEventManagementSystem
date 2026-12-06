namespace FieldEvents.Agent.Ingestion;

/// <summary>The Agent format: what a source sends (directly, or after mapping) to report an event.</summary>
public sealed record SourceEvent(
    string SourceEventId,
    string Title,
    string? Description,
    string Location);
