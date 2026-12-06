namespace FieldEvents.Agent.Ingestion;

/// <summary>Returned with 202 Accepted: the id under which the event will reach the Server.</summary>
public sealed record AcceptedEventResponse(Guid EventId);
