using FieldEvents.Api.Authentication;
using FieldEvents.Application.Events;
using FieldEvents.Contracts.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

[ApiController]
[Route(IngestionApi.EventsRoute)]
[Authorize(AuthenticationSchemes = AgentKeyAuthenticationHandler.SchemeName)]
public sealed class IngestionController(IEventIngestionService ingestionService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Ingest(IngestEventRequest request, CancellationToken cancellationToken)
    {
        var result = await ingestionService.IngestAsync(request, cancellationToken);
        return result == IngestResult.Created ? StatusCode(StatusCodes.Status201Created) : Ok();
    }
}
