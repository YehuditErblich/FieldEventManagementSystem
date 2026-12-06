namespace FieldEvents.Agent.Sources;

public sealed class SourceRegistration
{
    /// <summary>Base64 SHA-256 hash of the source's API key. The key itself is never stored.</summary>
    public string KeyHash { get; init; } = string.Empty;

    /// <summary>
    /// Optional declarative mapping for a source with its own format: target field -> JSON path in the source body
    /// (e.g. <c>Title</c> -> <c>$.alarm.name</c>). Null means the source already sends the Agent format.
    /// </summary>
    public Dictionary<string, string>? FieldMapping { get; init; }
}
