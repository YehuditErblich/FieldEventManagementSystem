namespace FieldEvents.Domain.Events;

/// <summary>One status change of an event: who made it and when. Rows are only added, never changed.</summary>
public sealed class EventStatusHistory
{
    private EventStatusHistory(Guid eventId, EventStatus fromStatus, EventStatus toStatus, DateTimeOffset changedAt, Guid changedByUserId)
    {
        EventId = eventId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedAt = changedAt;
        ChangedByUserId = changedByUserId;
    }

    public long Id { get; private set; }

    public Guid EventId { get; private set; }

    public EventStatus FromStatus { get; private set; }

    public EventStatus ToStatus { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    public Guid ChangedByUserId { get; private set; }

    internal static EventStatusHistory Record(Guid eventId, EventStatus from, EventStatus to, DateTimeOffset changedAt, Guid changedByUserId) =>
        new(eventId, from, to, changedAt, changedByUserId);
}
