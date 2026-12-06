using FieldEvents.Api.Authentication;
using FieldEvents.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

/// <summary>A browser registers its Web Push subscription here (one per device). Skeleton - the store throws until implemented.</summary>
[ApiController]
[Route("api/push/subscriptions")]
[Authorize(AuthenticationSchemes = Policies.UserScheme)]
public sealed class PushSubscriptionsController(IPushSubscriptionStore store) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Subscribe(PushSubscription subscription, CancellationToken cancellationToken)
    {
        await store.SaveAsync(User.GetUserId(), subscription, cancellationToken);
        return NoContent();
    }
}
