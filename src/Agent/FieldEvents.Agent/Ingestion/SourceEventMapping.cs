using FieldEvents.Contracts.Events;

namespace FieldEvents.Agent.Ingestion;

public static class SourceEventMapping
{
    public static IngestEventRequest ToIngestRequest(this SourceEvent sourceEvent, Guid eventId, string sourceId, DateTimeOffset receivedAt) =>
        new(
            eventId,
            sourceId,
            sourceEvent.SourceEventId,
            sourceEvent.Title,
            sourceEvent.Description,
            sourceEvent.Location,
            receivedAt);
}
