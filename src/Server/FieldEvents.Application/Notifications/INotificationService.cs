using FieldEvents.Application.Events;

namespace FieldEvents.Application.Notifications;

/// <summary>
/// Every notification goes through here, so each recipient is routed the same way: SignalR when connected,
/// Web Push when not. Only <see cref="NotifyEventCreatedAsync"/> is implemented; the rest are a skeleton.
/// </summary>
public interface INotificationService
{
    /// <summary>A new event arrived: every dispatcher is notified.</summary>
    Task NotifyEventCreatedAsync(EventResponse fieldEvent, CancellationToken cancellationToken);

    /// <summary>An event was assigned: the technician is notified, connected or not.</summary>
    Task NotifyEventAssignedAsync(EventResponse fieldEvent, Guid technicianId, CancellationToken cancellationToken);

    /// <summary>An event moved between technicians: both are notified - one loses it, the other receives it.</summary>
    Task NotifyEventTransferredAsync(EventResponse fieldEvent, Guid fromTechnicianId, Guid toTechnicianId, CancellationToken cancellationToken);

    /// <summary>A technician changed the status or sent a note: every dispatcher is notified.</summary>
    Task NotifyTechnicianUpdateAsync(EventResponse fieldEvent, string update, CancellationToken cancellationToken);
}
