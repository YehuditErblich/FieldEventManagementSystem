using FieldEvents.Application.Common;
using FieldEvents.Application.Events;
using FieldEvents.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FieldEvents.Application.Notifications;

/// <summary>
/// Routes each notification by the recipient's state: an open browser gets it in real time (SignalR),
/// a closed one gets a Web Push notification.
/// </summary>
public sealed partial class NotificationService(
    IAppDbContext db,
    IConnectionTracker connections,
    IRealtimeNotifier realtime,
    IPushSender push,
    ILogger<NotificationService> logger) : INotificationService
{
    private const string DispatcherEventsUrl = "/events";
    private const string SkeletonMessage = "Assignment and update notifications are a skeleton - see docs/architecture.md.";

    public async Task NotifyEventCreatedAsync(EventResponse fieldEvent, CancellationToken cancellationToken)
    {
        var dispatcherIds = await db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Dispatcher)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        foreach (var dispatcherId in dispatcherIds)
        {
            try
            {
                await NotifyAsync(dispatcherId, fieldEvent, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The event is already stored; one recipient's failed notification must not fail the others or the ingestion.
                LogNotificationFailed(exception, fieldEvent.Id, dispatcherId);
            }
        }
    }

    public Task NotifyEventAssignedAsync(EventResponse fieldEvent, Guid technicianId, CancellationToken cancellationToken) =>
        throw new NotImplementedException(SkeletonMessage);

    public Task NotifyEventTransferredAsync(
        EventResponse fieldEvent,
        Guid fromTechnicianId,
        Guid toTechnicianId,
        CancellationToken cancellationToken) =>
        throw new NotImplementedException(SkeletonMessage);

    public Task NotifyTechnicianUpdateAsync(EventResponse fieldEvent, string update, CancellationToken cancellationToken) =>
        throw new NotImplementedException(SkeletonMessage);

    private Task NotifyAsync(Guid dispatcherId, EventResponse fieldEvent, CancellationToken cancellationToken) =>
        connections.IsConnected(dispatcherId)
            ? realtime.EventCreatedAsync(dispatcherId, fieldEvent, cancellationToken)
            : push.SendAsync(dispatcherId, NewEventMessage(fieldEvent), cancellationToken);

    // A click opens the dispatcher's active list, where the new event is at the top.
    private static PushMessage NewEventMessage(EventResponse fieldEvent) =>
        new($"אירוע חדש: {fieldEvent.Title}", fieldEvent.Location, DispatcherEventsUrl);

    [LoggerMessage(Level = LogLevel.Error, Message = "Notification about event {EventId} to user {UserId} failed")]
    private partial void LogNotificationFailed(Exception exception, Guid eventId, Guid userId);
}
