---
name: backend-dotnet
description: Rules for writing .NET backend code - layered architecture, thin controllers, services, DTOs, validation, error handling, DI. Use for any change under src/Server.
---

# .NET backend

## Layers
| Layer | Contains | Must not |
|---|---|---|
| Domain | Entities, enums, value objects, domain rules, the event state machine | Reference any other project or EF/ASP.NET |
| Application | Service interfaces + implementations, DTOs, validators, `IAppDbContext`, mapping | Reference Infrastructure or ASP.NET types |
| Infrastructure | `AppDbContext`, EF configurations, migrations, encryption, email, file storage | Contain business rules |
| Api | Controllers, middleware, filters, `Program.cs` | Contain business logic or use DbContext |

Each layer exposes one `DependencyInjection.cs` with an `Add<Layer>(this IServiceCollection, IConfiguration)` extension.

## Controllers (thin)
```csharp
[ApiController]
[Route("api/events")]
[Authorize]
public sealed class EventsController(IEventService eventService) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventResponse>> GetById(int id, CancellationToken ct)
    {
        var result = await eventService.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
```
- One service call per action. No try/catch - global exception middleware handles errors.
- Never return entities - only DTOs.

## Services
- Business logic lives here. Use primary constructors and `sealed` classes.
- Return DTOs; map manually with small extension methods (`entity.ToResponse()`) - no AutoMapper.
- Expected failures (not found, conflict, validation) -> throw specific domain exceptions (`NotFoundException`, `ConflictException`, `ValidationException`) mapped to status codes by middleware, returned as `ProblemDetails`.

## Event state machine (Domain)
- Lives in `FieldEvents.Domain/Events/`. One declared transition table - the single source of truth:
```csharp
public static class EventStateMachine
{
    private static readonly Dictionary<EventStatus, EventStatus[]> Transitions = new()
    {
        [EventStatus.New]            = [EventStatus.Assigned, EventStatus.Cancelled],
        [EventStatus.Assigned]       = [EventStatus.InProgress, EventStatus.Assigned, EventStatus.Cancelled],
        [EventStatus.InProgress]     = [EventStatus.WaitingForInfo, EventStatus.Closed, EventStatus.Cancelled],
        [EventStatus.WaitingForInfo] = [EventStatus.InProgress, EventStatus.Cancelled],
        [EventStatus.Closed]         = [],
        [EventStatus.Cancelled]      = [],
    };

    public static bool CanTransition(EventStatus from, EventStatus to) =>
        Transitions[from].Contains(to);
}
```
- `Assigned -> Assigned` is a transfer to another technician.
- The entity changes status only through `FieldEvent.Transition(to, userId, now)`: it checks `CanTransition`, throws `InvalidStatusTransitionException` if not allowed, updates `Status`, and adds an `EventStatusHistory` record (from, to, `ChangedAt`, `ChangedByUserId`).
- No status setter is public. No transition logic outside the Domain.

## Validation
- FluentValidation for request DTOs, registered from the assembly. The service validates explicitly (`validator.ValidateAndThrowAsync`) as its first step, so validation runs the same way whatever calls the service; the exception handler maps the failure to `400`.
- Domain invariants enforced inside entities (private setters, factory/behavior methods).

## Configuration
- Strongly typed options (`IOptions<T>`) with `ValidateOnStart()`.
- No `IConfiguration` reads inside services.

## General
- `async`/`await` with `CancellationToken` everywhere for I/O. Never `.Result` / `.Wait()`.
- Logging via `ILogger<T>` with structured templates (`"Event {EventId} created"`); never log secrets or personal data.
- `DateTime.UtcNow` via injected `TimeProvider` for testability.
