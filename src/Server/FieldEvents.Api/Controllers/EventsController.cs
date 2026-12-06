using FieldEvents.Api.Authentication;
using FieldEvents.Application.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

[ApiController]
[Route("api/events")]
[Authorize(AuthenticationSchemes = Policies.UserScheme, Policy = Policies.Dispatcher)]
public sealed class EventsController(EventQueryService eventQueryService, ManualReportService manualReportService)
    : ControllerBase
{
    private const int DefaultPageSize = 50;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> ListActive(
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = DefaultPageSize) =>
        Ok(await eventQueryService.ListActiveAsync(page, pageSize, cancellationToken));

    [HttpGet("{eventId:guid}/history")]
    public async Task<ActionResult<IReadOnlyList<EventStatusHistoryResponse>>> History(Guid eventId, CancellationToken cancellationToken) =>
        Ok(await eventQueryService.GetHistoryAsync(eventId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ReportedEventResponse>> Report(ManualEventRequest request, CancellationToken cancellationToken)
    {
        var eventId = await manualReportService.ReportAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ReportedEventResponse(eventId));
    }
}
