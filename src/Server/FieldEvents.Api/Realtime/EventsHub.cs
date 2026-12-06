using FieldEvents.Api.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FieldEvents.Api.Realtime;

/// <summary>Real-time channel to open browsers. Clients only listen; it holds no business logic.</summary>
[Authorize(AuthenticationSchemes = Policies.UserScheme)]
public sealed class EventsHub(ConnectionTracker connections) : Hub
{
    public override async Task OnConnectedAsync()
    {
        connections.Connected(UserId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Disconnected(UserId);
        await base.OnDisconnectedAsync(exception);
    }

    private Guid UserId => Guid.Parse(Context.UserIdentifier!);
}
