using FieldEvents.Domain.Events;

namespace FieldEvents.Application.Events;

public sealed class EventUpdateService : IEventUpdateService
{
    private const string Message = "Event updates are a skeleton - see docs/architecture.md.";

    public Task ChangeStatusAsync(Guid eventId, EventStatus status, Guid userId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);

    public Task SetPriorityAsync(Guid eventId, EventPriority priority, Guid dispatcherId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);

    public Task AddNoteAsync(Guid eventId, string text, Guid technicianId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);

    public Task<IReadOnlyList<EventStatusHistoryResponse>> GetHistoryAsync(Guid eventId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);
}
