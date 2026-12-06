using FieldEvents.Application.Events;

namespace FieldEvents.Application.Assignments;

public sealed class AssignmentService : IAssignmentService
{
    private const string Message = "Event assignment is a skeleton - see docs/architecture.md.";

    public Task AssignAsync(Guid eventId, Guid technicianId, Guid dispatcherId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);

    public Task TransferAsync(Guid eventId, Guid toTechnicianId, Guid dispatcherId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);

    public Task RequestAsync(Guid eventId, Guid technicianId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);

    public Task<IReadOnlyList<EventResponse>> ListUnassignedAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);

    public Task<IReadOnlyList<EventResponse>> ListAssignedAsync(Guid technicianId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(Message);
}
