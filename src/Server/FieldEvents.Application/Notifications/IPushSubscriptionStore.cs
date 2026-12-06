namespace FieldEvents.Application.Notifications;

/// <summary>Stores the Web Push subscriptions of each user (several devices per user).</summary>
public interface IPushSubscriptionStore
{
    Task SaveAsync(Guid userId, PushSubscription subscription, CancellationToken cancellationToken);

    Task<IReadOnlyList<PushSubscription>> ListForUserAsync(Guid userId, CancellationToken cancellationToken);
}
