using System.Text.Json;
using FieldEvents.Agent.Delivery;
using FieldEvents.Agent.Outbox;
using FieldEvents.Agent.Sources;
using FieldEvents.Contracts.Events;
using FieldEvents.Hosting;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Agent.Ingestion;

/// <summary>Accepts an event from a source: maps it, validates it, and stores it durably in the outbox.</summary>
public sealed class EventIngestionService(
    AgentDbContext db,
    SourceRegistry sources,
    IValidator<IngestEventRequest> validator,
    DeliverySignal deliverySignal,
    TimeProvider timeProvider)
{
    public async Task<Guid> AcceptAsync(string sourceId, JsonElement body, CancellationToken cancellationToken)
    {
        // Mapping runs before the save, so the outbox holds only the shared format.
        var sourceEvent = sources.AdapterFor(sourceId).Adapt(body);
        var request = sourceEvent.ToIngestRequest(Guid.NewGuid(), sourceId, timeProvider.GetUtcNow());

        // The same rules the Server applies, so an event accepted here is never rejected there.
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var payload = JsonSerializer.Serialize(sourceEvent, JsonSerializerOptions.Web);
        var existing = await db.OutboxEvents
            .AsNoTracking()
            .Where(e => e.SourceId == sourceId && e.SourceEventId == sourceEvent.SourceEventId)
            .Select(e => new { e.EventId, e.Payload })
            .SingleOrDefaultAsync(cancellationToken);

        if (existing is not null)
        {
            return existing.Payload == payload
                ? existing.EventId
                : throw new ConflictException($"Source event '{sourceEvent.SourceEventId}' was already received with different content.");
        }

        db.OutboxEvents.Add(OutboxEvent.Accept(request.EventId, sourceId, request.SourceEventId, payload, request.ReceivedAt));
        await db.SaveChangesAsync(cancellationToken);

        // Saved first, then sent: a crash between the two only delays delivery to the next poll.
        deliverySignal.Notify();
        return request.EventId;
    }
}
