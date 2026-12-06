namespace FieldEvents.Domain.Events;

/// <summary>The allowed status transitions - the single source of truth for an event's lifecycle.</summary>
public static class EventStateMachine
{
    private static readonly Dictionary<EventStatus, EventStatus[]> Transitions = new()
    {
        [EventStatus.New] = [EventStatus.Assigned, EventStatus.Cancelled],
        // Assigned -> Assigned is a transfer to another technician.
        [EventStatus.Assigned] = [EventStatus.InProgress, EventStatus.Assigned, EventStatus.Cancelled],
        [EventStatus.InProgress] = [EventStatus.WaitingForInfo, EventStatus.Closed, EventStatus.Cancelled],
        [EventStatus.WaitingForInfo] = [EventStatus.InProgress, EventStatus.Cancelled],
        [EventStatus.Closed] = [],
        [EventStatus.Cancelled] = [],
    };

    public static bool CanTransition(EventStatus from, EventStatus to) => Transitions[from].Contains(to);
}
