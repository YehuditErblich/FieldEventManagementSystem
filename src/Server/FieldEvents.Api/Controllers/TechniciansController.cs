using FieldEvents.Api.Authentication;
using FieldEvents.Application.Technicians;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

[ApiController]
[Route("api/technicians")]
[Authorize(AuthenticationSchemes = Policies.UserScheme, Policy = Policies.Dispatcher)]
public sealed class TechniciansController(ITechnicianBoard board) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TechnicianStatusResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await board.ListAsync(cancellationToken));
}
