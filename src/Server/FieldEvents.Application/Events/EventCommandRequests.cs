using FieldEvents.Domain.Events;

namespace FieldEvents.Application.Events;

public sealed record AssignRequest(Guid TechnicianId);

public sealed record ChangeStatusRequest(EventStatus Status);

public sealed record SetPriorityRequest(EventPriority Priority);

public sealed record AddNoteRequest(string Text);
