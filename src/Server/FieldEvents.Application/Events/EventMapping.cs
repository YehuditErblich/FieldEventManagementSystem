using System.Linq.Expressions;
using FieldEvents.Domain.Events;

namespace FieldEvents.Application.Events;

public static class EventMapping
{
    /// <summary>One mapping, used both in SQL projections and in memory, so the two can never differ.</summary>
    public static readonly Expression<Func<FieldEvent, EventResponse>> Projection = e => new EventResponse(
        e.Id,
        e.SourceId,
        e.Title,
        e.Description,
        e.Location,
        e.Status.ToString(),
        e.Priority.ToString(),
        e.AssignedTechnicianId,
        e.ReceivedAt);

    private static readonly Func<FieldEvent, EventResponse> Map = Projection.Compile();

    public static EventResponse ToResponse(this FieldEvent fieldEvent) => Map(fieldEvent);
}
