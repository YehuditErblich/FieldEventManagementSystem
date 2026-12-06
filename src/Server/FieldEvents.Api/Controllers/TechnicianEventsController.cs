using FieldEvents.Api.Authentication;
using FieldEvents.Application.Assignments;
using FieldEvents.Application.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

/// <summary>
/// Technician actions. Skeleton - the services throw until implemented. The technician id always comes from the
/// token, never from the request, and the service checks the event is assigned to that technician.
/// </summary>
[ApiController]
[Route("api/technician/events")]
[Authorize(AuthenticationSchemes = Policies.UserScheme, Policy = Policies.Technician)]
public sealed class TechnicianEventsController(IAssignmentService assignments, IEventUpdateService updates) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> ListMine(CancellationToken cancellationToken) =>
        Ok(await assignments.ListAssignedAsync(User.GetUserId(), cancellationToken));

    [HttpGet("available")]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> ListAvailable(CancellationToken cancellationToken) =>
        Ok(await assignments.ListUnassignedAsync(cancellationToken));

    [HttpPost("{eventId:guid}/request")]
    public async Task<IActionResult> RequestToTake(Guid eventId, CancellationToken cancellationToken)
    {
        await assignments.RequestAsync(eventId, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    [HttpPut("{eventId:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid eventId, ChangeStatusRequest request, CancellationToken cancellationToken)
    {
        await updates.ChangeStatusAsync(eventId, request.Status, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    [HttpPost("{eventId:guid}/notes")]
    public async Task<IActionResult> AddNote(Guid eventId, AddNoteRequest request, CancellationToken cancellationToken)
    {
        await updates.AddNoteAsync(eventId, request.Text, User.GetUserId(), cancellationToken);
        return NoContent();
    }
}
