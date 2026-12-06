using FieldEvents.Domain.Events;

namespace FieldEvents.Application.Events;

/// <summary>Changes to an existing event by its users. Skeleton - see docs/architecture.md.</summary>
public interface IEventUpdateService
{
    /// <summary>
    /// Moves the event through the state machine; an invalid transition is rejected and recorded nowhere.
    /// A dispatcher may change any event (e.g. close or cancel it); a technician only an event assigned to them.
    /// </summary>
    Task ChangeStatusAsync(Guid eventId, EventStatus status, Guid userId, CancellationToken cancellationToken);

    Task SetPriorityAsync(Guid eventId, EventPriority priority, Guid dispatcherId, CancellationToken cancellationToken);

    /// <summary>Technician sends a note on an active event; the dispatchers are notified.</summary>
    Task AddNoteAsync(Guid eventId, string text, Guid technicianId, CancellationToken cancellationToken);

    Task<IReadOnlyList<EventStatusHistoryResponse>> GetHistoryAsync(Guid eventId, CancellationToken cancellationToken);
}
