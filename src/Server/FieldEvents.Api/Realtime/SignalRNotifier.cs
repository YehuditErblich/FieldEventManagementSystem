using FieldEvents.Application.Events;
using FieldEvents.Application.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace FieldEvents.Api.Realtime;

public sealed class SignalRNotifier(IHubContext<EventsHub> hub) : IRealtimeNotifier
{
    public Task EventCreatedAsync(Guid userId, EventResponse fieldEvent, CancellationToken cancellationToken) =>
        hub.Clients.User(userId.ToString()).SendAsync(HubMessages.EventCreated, fieldEvent, cancellationToken);
}
