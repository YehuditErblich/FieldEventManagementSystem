namespace FieldEvents.Application.Events;

public sealed record EventResponse(
    Guid Id,
    string SourceId,
    string Title,
    string? Description,
    string Location,
    string Status,
    string Priority,
    Guid? AssignedTechnicianId,
    DateTimeOffset ReceivedAt);
