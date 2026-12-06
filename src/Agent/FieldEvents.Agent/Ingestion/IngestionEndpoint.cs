using System.Security.Claims;
using System.Text.Json;

namespace FieldEvents.Agent.Ingestion;

public static class IngestionEndpoint
{
    public const string Route = "/api/events";

    public static IEndpointRouteBuilder MapIngestion(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Route, AcceptAsync);
        return endpoints;
    }

    // 202 is returned only after the event is saved in the outbox, so an accepted event is never lost.
    private static async Task<IResult> AcceptAsync(
        JsonElement body,
        ClaimsPrincipal source,
        EventIngestionService ingestion,
        CancellationToken cancellationToken)
    {
        var eventId = await ingestion.AcceptAsync(source.Identity!.Name!, body, cancellationToken);
        return Results.Accepted(value: new AcceptedEventResponse(eventId));
    }
}
