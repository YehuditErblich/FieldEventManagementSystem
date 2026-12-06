using FieldEvents.Application.Common;
using FieldEvents.Application.Notifications;
using FieldEvents.Contracts.Events;
using FieldEvents.Domain.Events;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Application.Events;

public sealed class EventIngestionService(
    IAppDbContext db,
    IValidator<IngestEventRequest> validator,
    INotificationService notifications) : IEventIngestionService
{
    public async Task<IngestResult> IngestAsync(IngestEventRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        // The Agent retries until it gets a success response, so a known EventId is a repeated delivery, not an error.
        if (await db.Events.AnyAsync(e => e.Id == request.EventId, cancellationToken))
        {
            return IngestResult.AlreadyExists;
        }

        var fieldEvent = FieldEvent.Receive(
            request.EventId,
            request.SourceId,
            request.SourceEventId,
            request.Title,
            request.Description,
            request.Location,
            request.ReceivedAt);

        db.Events.Add(fieldEvent);
        await db.SaveChangesAsync(cancellationToken);

        // Notify only after the save: a dispatcher is never told about an event that is not stored.
        await notifications.NotifyEventCreatedAsync(fieldEvent.ToResponse(), cancellationToken);
        return IngestResult.Created;
    }
}
