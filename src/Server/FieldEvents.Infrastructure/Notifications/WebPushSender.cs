using System.Net;
using System.Text.Json;
using FieldEvents.Application.Notifications;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using LibPushMessage = Lib.Net.Http.WebPush.PushMessage;
using LibPushSubscription = Lib.Net.Http.WebPush.PushSubscription;
using PushMessage = FieldEvents.Application.Notifications.PushMessage;
using PushSubscription = FieldEvents.Application.Notifications.PushSubscription;

namespace FieldEvents.Infrastructure.Notifications;

/// <summary>
/// Sends a Web Push message to every device the user subscribed. The browser's push service delivers it to the
/// Service Worker even when no tab of the app is open.
/// </summary>
public sealed partial class WebPushSender(
    PushServiceClient pushClient,
    IPushSubscriptionStore subscriptions,
    IOptions<VapidOptions> vapidOptions,
    ILogger<WebPushSender> logger) : IPushSender
{
    public async Task SendAsync(Guid userId, PushMessage message, CancellationToken cancellationToken)
    {
        var vapid = vapidOptions.Value;
        var authentication = new VapidAuthentication(vapid.PublicKey, vapid.PrivateKey) { Subject = vapid.Subject };
        var content = new LibPushMessage(JsonSerializer.Serialize(message, JsonSerializerOptions.Web));

        foreach (var subscription in await subscriptions.ListForUserAsync(userId, cancellationToken))
        {
            try
            {
                await pushClient.RequestPushMessageDeliveryAsync(ToLibrary(subscription), content, authentication, cancellationToken);
            }
            catch (PushServiceClientException exception)
                when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
            {
                // The browser unsubscribed or was reset; this endpoint will never work again.
                await subscriptions.RemoveAsync(subscription.Endpoint, cancellationToken);
                LogSubscriptionRemoved(userId);
            }
        }
    }

    private static LibPushSubscription ToLibrary(PushSubscription subscription) => new()
    {
        Endpoint = subscription.Endpoint,
        Keys = new Dictionary<string, string>
        {
            ["p256dh"] = subscription.P256dh,
            ["auth"] = subscription.Auth,
        },
    };

    [LoggerMessage(Level = LogLevel.Information, Message = "Removed an expired push subscription of user {UserId}")]
    private partial void LogSubscriptionRemoved(Guid userId);
}
