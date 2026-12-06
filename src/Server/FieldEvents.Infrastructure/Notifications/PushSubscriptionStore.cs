using FieldEvents.Application.Notifications;

namespace FieldEvents.Infrastructure.Notifications;

/// <summary>Skeleton - see docs/architecture.md. A real store keeps one row per device, with p256dh and auth encrypted (AES-GCM).</summary>
public sealed class PushSubscriptionStore : IPushSubscriptionStore
{
    public Task SaveAsync(Guid userId, PushSubscription subscription, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Push subscription storage is a skeleton - see docs/architecture.md.");

    public Task<IReadOnlyList<PushSubscription>> ListForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Push subscription storage is a skeleton - see docs/architecture.md.");
}
