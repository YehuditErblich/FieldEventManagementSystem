using FieldEvents.Api.Authentication;
using FieldEvents.Application.Assignments;
using FieldEvents.Application.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

/// <summary>Dispatcher actions on an event. Skeleton - the services throw until implemented.</summary>
[ApiController]
[Route("api/events/{eventId:guid}")]
[Authorize(AuthenticationSchemes = Policies.UserScheme, Policy = Policies.Dispatcher)]
public sealed class DispatcherEventsController(IAssignmentService assignments, IEventUpdateService updates) : ControllerBase
{
    [HttpPost("assignment")]
    public async Task<IActionResult> Assign(Guid eventId, AssignRequest request, CancellationToken cancellationToken)
    {
        await assignments.AssignAsync(eventId, request.TechnicianId, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    [HttpPut("assignment")]
    public async Task<IActionResult> Transfer(Guid eventId, AssignRequest request, CancellationToken cancellationToken)
    {
        await assignments.TransferAsync(eventId, request.TechnicianId, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    /// <summary>Close or cancel an event; the state machine rejects any status the event cannot move to.</summary>
    [HttpPut("status")]
    public async Task<IActionResult> ChangeStatus(Guid eventId, ChangeStatusRequest request, CancellationToken cancellationToken)
    {
        await updates.ChangeStatusAsync(eventId, request.Status, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    [HttpPut("priority")]
    public async Task<IActionResult> SetPriority(Guid eventId, SetPriorityRequest request, CancellationToken cancellationToken)
    {
        await updates.SetPriorityAsync(eventId, request.Priority, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<EventStatusHistoryResponse>>> History(Guid eventId, CancellationToken cancellationToken) =>
        Ok(await updates.GetHistoryAsync(eventId, cancellationToken));
}
