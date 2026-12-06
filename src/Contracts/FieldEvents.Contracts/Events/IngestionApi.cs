namespace FieldEvents.Contracts.Events;

/// <summary>
/// The Server endpoint the Agent calls, and the header carrying the Agent's key.
/// Responses: 201 Created (new event), 200 OK (already received), 400 (invalid, permanent), 401 (bad key, permanent).
/// </summary>
public static class IngestionApi
{
    public const string EventsRoute = "api/ingestion/events";
    public const string ApiKeyHeader = "X-Agent-Key";
}
