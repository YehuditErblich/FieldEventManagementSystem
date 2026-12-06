using FieldEvents.Application.Events;

namespace FieldEvents.Application.Notifications;

/// <summary>Pushes a message to a connected user's open browser (implemented with SignalR in the Api layer).</summary>
public interface IRealtimeNotifier
{
    Task EventCreatedAsync(Guid userId, EventResponse fieldEvent, CancellationToken cancellationToken);
}
