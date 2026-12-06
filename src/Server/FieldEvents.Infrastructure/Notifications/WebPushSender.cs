using FieldEvents.Application.Notifications;

namespace FieldEvents.Infrastructure.Notifications;

/// <summary>Skeleton - see docs/architecture.md. A real sender signs with the VAPID keys and posts to each subscription endpoint.</summary>
public sealed class WebPushSender : IPushSender
{
    public Task SendAsync(Guid userId, PushMessage message, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Web Push delivery is a skeleton - see docs/architecture.md.");
}
