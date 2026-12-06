using FieldEvents.Contracts.Events;

namespace FieldEvents.Application.Events;

/// <summary>
/// Manual reports enter through the same ingestion as Agent events, so they get the same validation, storage and
/// real-time notification. They skip the Agent: its job is authenticating external systems by source key, and a
/// browser cannot keep such a key secret - the dispatcher is already authenticated by JWT.
/// </summary>
public sealed class ManualReportService(IEventIngestionService ingestion, TimeProvider timeProvider)
{
    public const string SourceId = "manual";

    public async Task<Guid> ReportAsync(ManualEventRequest request, CancellationToken cancellationToken)
    {
        var eventId = Guid.NewGuid();
        await ingestion.IngestAsync(
            new IngestEventRequest(
                eventId,
                SourceId,
                eventId.ToString(),
                request.Title,
                request.Description,
                request.Location,
                timeProvider.GetUtcNow()),
            cancellationToken);

        return eventId;
    }
}
