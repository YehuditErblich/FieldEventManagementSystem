using FieldEvents.Agent.Ingestion;
using FieldEvents.Agent.Outbox;
using FieldEvents.Contracts.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace FieldEvents.Agent.Delivery;

/// <summary>
/// Sends pending outbox events to the Server. A new event is sent immediately (ingestion wakes the worker through
/// <see cref="DeliverySignal"/>); the poll interval only paces retries and picks up events left from before a restart.
/// Each event is sent outside any transaction and keeps its EventId on every attempt, so a retry after a lost response
/// is harmless (the Server is idempotent on EventId).
/// </summary>
public sealed partial class DeliveryWorker(
    IServiceScopeFactory scopeFactory,
    DeliverySignal signal,
    IOptions<DeliveryOptions> options,
    TimeProvider timeProvider,
    ILogger<DeliveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DeliverDueEventsAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // E.g. the Agent database is briefly unavailable: the next cycle tries again instead of stopping the Agent.
                LogCycleFailed(exception);
            }

            await WaitForWorkAsync(stoppingToken);
        }
    }

    /// <summary>Waits until a new event is saved or the poll interval passes, whichever comes first.</summary>
    private async Task WaitForWorkAsync(CancellationToken stoppingToken)
    {
        using var pollTimeout = new CancellationTokenSource(options.Value.PollInterval, timeProvider);
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, pollTimeout.Token);
        try
        {
            await signal.WaitAsync(wait.Token);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            // The poll interval passed with no new event: time to check for due retries.
        }
    }

    private async Task DeliverDueEventsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentDbContext>();
        var server = scope.ServiceProvider.GetRequiredService<ServerClient>();
        var now = timeProvider.GetUtcNow();

        var dueEvents = await db.OutboxEvents
            .Where(e => e.Status == OutboxStatus.Pending && e.NextAttemptAt <= now)
            .OrderBy(e => e.NextAttemptAt)
            .Take(options.Value.BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var outboxEvent in dueEvents)
        {
            var (result, error) = await server.SendAsync(ToRequest(outboxEvent), cancellationToken);
            Apply(outboxEvent, result, error);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private void Apply(OutboxEvent outboxEvent, DeliveryResult result, string? error)
    {
        switch (result)
        {
            case DeliveryResult.Delivered:
                outboxEvent.MarkDelivered();
                LogDelivered(outboxEvent.EventId);
                break;
            case DeliveryResult.Transient:
                outboxEvent.ScheduleRetry(error!, timeProvider.GetUtcNow());
                LogRetry(outboxEvent.EventId, outboxEvent.AttemptCount, outboxEvent.NextAttemptAt, error!);
                break;
            case DeliveryResult.Permanent:
                outboxEvent.MarkFailed(error!);
                LogFailed(outboxEvent.EventId, error!);
                break;
        }
    }

    private static IngestEventRequest ToRequest(OutboxEvent outboxEvent) =>
        JsonSerializer.Deserialize<SourceEvent>(outboxEvent.Payload, JsonSerializerOptions.Web)!
            .ToIngestRequest(outboxEvent.EventId, outboxEvent.SourceId, outboxEvent.ReceivedAt);

    [LoggerMessage(Level = LogLevel.Information, Message = "Event {EventId} delivered to the Server")]
    private partial void LogDelivered(Guid eventId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Event {EventId} attempt {AttemptCount} failed, next attempt at {NextAttemptAt}: {Error}")]
    private partial void LogRetry(Guid eventId, int attemptCount, DateTimeOffset nextAttemptAt, string error);

    [LoggerMessage(Level = LogLevel.Error, Message = "Event {EventId} rejected by the Server and will not be retried: {Error}")]
    private partial void LogFailed(Guid eventId, string error);

    [LoggerMessage(Level = LogLevel.Error, Message = "Delivery cycle failed; retrying on the next tick")]
    private partial void LogCycleFailed(Exception exception);
}
