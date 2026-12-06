using System.Collections.Concurrent;
using FieldEvents.Application.Notifications;

namespace FieldEvents.Api.Realtime;

/// <summary>
/// Counts open SignalR connections per user in memory. A user with at least one open connection (any tab or device)
/// is connected. Works for a single Server instance; several instances need a shared store (backplane).
/// </summary>
public sealed class ConnectionTracker : IConnectionTracker
{
    private readonly ConcurrentDictionary<Guid, int> _connections = new();

    public bool IsConnected(Guid userId) => _connections.ContainsKey(userId);

    public void Connected(Guid userId) => _connections.AddOrUpdate(userId, 1, (_, count) => count + 1);

    public void Disconnected(Guid userId)
    {
        if (_connections.AddOrUpdate(userId, 0, (_, count) => count - 1) <= 0)
        {
            // Remove only if no new connection arrived in between.
            _connections.TryRemove(KeyValuePair.Create(userId, 0));
        }
    }
}
