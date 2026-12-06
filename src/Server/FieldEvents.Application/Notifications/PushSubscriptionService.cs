using FluentValidation;

namespace FieldEvents.Application.Notifications;

/// <summary>Registers a browser for Web Push. The endpoint is a URL the Server will call, so it is validated first.</summary>
public sealed class PushSubscriptionService(IPushSubscriptionStore store, IValidator<PushSubscription> validator)
{
    public async Task SubscribeAsync(Guid userId, PushSubscription subscription, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(subscription, cancellationToken);
        await store.SaveAsync(userId, subscription, cancellationToken);
    }
}
