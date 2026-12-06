using FieldEvents.Agent.Delivery;

namespace FieldEvents.Agent.Outbox;

/// <summary>An event accepted from a source and waiting to be delivered to the Server.</summary>
public sealed class OutboxEvent
{
    private OutboxEvent(Guid eventId, string sourceId, string sourceEventId, string payload, DateTimeOffset receivedAt)
    {
        EventId = eventId;
        SourceId = sourceId;
        SourceEventId = sourceEventId;
        Payload = payload;
        ReceivedAt = receivedAt;
        Status = OutboxStatus.Pending;
        NextAttemptAt = receivedAt;
    }

    public Guid EventId { get; private set; }

    public string SourceId { get; private set; }

    public string SourceEventId { get; private set; }

    /// <summary>The event content as JSON, in the Agent format (after mapping).</summary>
    public string Payload { get; private set; }

    public DateTimeOffset ReceivedAt { get; private set; }

    public OutboxStatus Status { get; private set; }

    public int AttemptCount { get; private set; }

    public DateTimeOffset NextAttemptAt { get; private set; }

    public string? LastError { get; private set; }

    public static OutboxEvent Accept(Guid eventId, string sourceId, string sourceEventId, string payload, DateTimeOffset receivedAt) =>
        new(eventId, sourceId, sourceEventId, payload, receivedAt);

    public void MarkDelivered()
    {
        AttemptCount++;
        Status = OutboxStatus.Delivered;
        LastError = null;
    }

    public void ScheduleRetry(string error, DateTimeOffset now)
    {
        AttemptCount++;
        LastError = error;
        NextAttemptAt = now + RetryPolicy.NextDelay(AttemptCount);
    }

    public void MarkFailed(string error)
    {
        AttemptCount++;
        Status = OutboxStatus.Failed;
        LastError = error;
    }
}
