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

    private Task NotifyAsync(Guid dispatcherId, EventResponse fieldEvent, CancellationToken cancellationToken) =>
        connections.IsConnected(dispatcherId)
            ? realtime.EventCreatedAsync(dispatcherId, fieldEvent, cancellationToken)
            : push.SendAsync(dispatcherId, NewEventMessage(fieldEvent), cancellationToken);

    private static PushMessage NewEventMessage(EventResponse fieldEvent) =>
        new($"New event: {fieldEvent.Title}", fieldEvent.Location, $"/events/{fieldEvent.Id}");

    [LoggerMessage(Level = LogLevel.Error, Message = "Notification about event {EventId} to user {UserId} failed")]
    private partial void LogNotificationFailed(Exception exception, Guid eventId, Guid userId);
}
