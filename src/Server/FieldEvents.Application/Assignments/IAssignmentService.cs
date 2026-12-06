using FieldEvents.Application.Events;

namespace FieldEvents.Application.Assignments;

/// <summary>
/// Assigning events to technicians. Skeleton - see docs/architecture.md.
/// Every change of assignment goes through <c>FieldEvent.Transition</c>, so it is checked and recorded in the history.
/// </summary>
public interface IAssignmentService
{
    /// <summary>Dispatcher assigns an event to any technician, connected or not; the technician is notified.</summary>
    Task AssignAsync(Guid eventId, Guid technicianId, Guid dispatcherId, CancellationToken cancellationToken);

    /// <summary>Dispatcher moves an event to another technician (Assigned -> Assigned); both technicians are notified.</summary>
    Task TransferAsync(Guid eventId, Guid toTechnicianId, Guid dispatcherId, CancellationToken cancellationToken);

    /// <summary>Technician asks to take an unassigned event; the dispatchers are notified and decide.</summary>
    Task RequestAsync(Guid eventId, Guid technicianId, CancellationToken cancellationToken);

    /// <summary>Unassigned events (status New) a technician may ask to take.</summary>
    Task<IReadOnlyList<EventResponse>> ListUnassignedAsync(CancellationToken cancellationToken);

    /// <summary>The events assigned to one technician - a technician sees only these.</summary>
    Task<IReadOnlyList<EventResponse>> ListAssignedAsync(Guid technicianId, CancellationToken cancellationToken);
}
