namespace FieldEvents.Application.Notifications;

/// <summary>Knows which users currently have an open real-time connection (browser open).</summary>
public interface IConnectionTracker
{
    bool IsConnected(Guid userId);
}
