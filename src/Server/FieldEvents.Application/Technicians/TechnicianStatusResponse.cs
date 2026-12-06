using FieldEvents.Application.Events;

namespace FieldEvents.Application.Technicians;

public sealed record TechnicianStatusResponse(Guid Id, string UserName, bool IsConnected, IReadOnlyList<EventResponse> ActiveEvents);
