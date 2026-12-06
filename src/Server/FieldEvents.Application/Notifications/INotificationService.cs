using FieldEvents.Application.Events;

namespace FieldEvents.Application.Notifications;

public interface INotificationService
{
    Task NotifyEventCreatedAsync(EventResponse fieldEvent, CancellationToken cancellationToken);
}
