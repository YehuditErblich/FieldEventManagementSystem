using FieldEvents.Agent.Delivery;
using FieldEvents.Agent.Outbox;
using Shouldly;

namespace FieldEvents.UnitTests.Agent;

public sealed class OutboxEventTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Accept_NewEvent_IsPendingAndDueImmediately()
    {
        var outboxEvent = NewEvent();

        outboxEvent.Status.ShouldBe(OutboxStatus.Pending);
        outboxEvent.NextAttemptAt.ShouldBe(Now);
    }

    [Fact]
    public void ScheduleRetry_TransientFailure_StaysPendingAndWaitsByPolicy()
    {
        var outboxEvent = NewEvent();

        outboxEvent.ScheduleRetry("Server unreachable", Now);
        outboxEvent.ScheduleRetry("Server unreachable", Now);

        outboxEvent.Status.ShouldBe(OutboxStatus.Pending);
        outboxEvent.AttemptCount.ShouldBe(2);
        outboxEvent.NextAttemptAt.ShouldBe(Now + RetryPolicy.NextDelay(2));
        outboxEvent.LastError.ShouldBe("Server unreachable");
    }

    [Fact]
    public void MarkFailed_PermanentFailure_StopsWithReason()
    {
        var outboxEvent = NewEvent();

        outboxEvent.MarkFailed("Server returned 400.");

        outboxEvent.Status.ShouldBe(OutboxStatus.Failed);
        outboxEvent.LastError.ShouldBe("Server returned 400.");
    }

    [Fact]
    public void MarkDelivered_AfterRetries_ClearsLastError()
    {
        var outboxEvent = NewEvent();
        outboxEvent.ScheduleRetry("Server unreachable", Now);

        outboxEvent.MarkDelivered();

        outboxEvent.Status.ShouldBe(OutboxStatus.Delivered);
        outboxEvent.AttemptCount.ShouldBe(2);
        outboxEvent.LastError.ShouldBeNull();
    }

    private static OutboxEvent NewEvent() =>
        OutboxEvent.Accept(Guid.NewGuid(), "sensor-gateway", "src-1", "{}", Now);
}
