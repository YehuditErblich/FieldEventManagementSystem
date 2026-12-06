namespace FieldEvents.Application.Notifications;

/// <summary>Sends a Web Push notification to every device the user subscribed, for when the browser is closed.</summary>
public interface IPushSender
{
    Task SendAsync(Guid userId, PushMessage message, CancellationToken cancellationToken);
}
