namespace FieldEvents.Application.Events;

public sealed record EventStatusHistoryResponse(string FromStatus, string ToStatus, DateTimeOffset ChangedAt, string ChangedBy);
