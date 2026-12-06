using FieldEvents.Api.Authentication;
using FieldEvents.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FieldEvents.Api.Controllers;

/// <summary>A browser registers its Web Push subscription here (one per device).</summary>
[ApiController]
[Route("api/push")]
[Authorize(AuthenticationSchemes = Policies.UserScheme)]
public sealed class PushSubscriptionsController(PushSubscriptionService pushSubscriptions) : ControllerBase
{
    /// <summary>The browser needs the VAPID public key to subscribe. It is public by design.</summary>
    [HttpGet("public-key")]
    public ActionResult<string> GetPublicKey([FromServices] IOptions<VapidOptions> vapidOptions) =>
        vapidOptions.Value.PublicKey;

    [HttpPost("subscriptions")]
    public async Task<IActionResult> Subscribe(PushSubscription subscription, CancellationToken cancellationToken)
    {
        await pushSubscriptions.SubscribeAsync(User.GetUserId(), subscription, cancellationToken);
        return NoContent();
    }
}
