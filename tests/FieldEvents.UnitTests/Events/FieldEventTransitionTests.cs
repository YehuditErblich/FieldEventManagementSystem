using FieldEvents.Domain.Events;
using Shouldly;

namespace FieldEvents.UnitTests.Events;

public sealed class FieldEventTransitionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Receive_NewEvent_StartsAsNewWithNoHistory()
    {
        var fieldEvent = NewEvent();

        fieldEvent.Status.ShouldBe(EventStatus.New);
        fieldEvent.StatusHistory.ShouldBeEmpty();
    }

    [Fact]
    public void Transition_AllowedTransition_ChangesStatusAndRecordsWhoAndWhen()
    {
        var fieldEvent = NewEvent();

        fieldEvent.Transition(EventStatus.Assigned, UserId, Now);

        fieldEvent.Status.ShouldBe(EventStatus.Assigned);
        var record = fieldEvent.StatusHistory.ShouldHaveSingleItem();
        record.ShouldSatisfyAllConditions(
            () => record.EventId.ShouldBe(fieldEvent.Id),
            () => record.FromStatus.ShouldBe(EventStatus.New),
            () => record.ToStatus.ShouldBe(EventStatus.Assigned),
            () => record.ChangedAt.ShouldBe(Now),
            () => record.ChangedByUserId.ShouldBe(UserId));
    }

    [Fact]
    public void Transition_DisallowedTransition_ThrowsAndChangesNothing()
    {
        var fieldEvent = NewEvent();

        var exception = Should.Throw<InvalidStatusTransitionException>(
            () => fieldEvent.Transition(EventStatus.Closed, UserId, Now));

        exception.From.ShouldBe(EventStatus.New);
        exception.To.ShouldBe(EventStatus.Closed);
        fieldEvent.Status.ShouldBe(EventStatus.New);
        fieldEvent.StatusHistory.ShouldBeEmpty();
    }

    [Fact]
    public void Transition_FullLifecycle_RecordsEveryStepInOrder()
    {
        var fieldEvent = NewEvent();
        EventStatus[] path = [EventStatus.Assigned, EventStatus.InProgress, EventStatus.WaitingForInfo, EventStatus.InProgress, EventStatus.Closed];

        foreach (var status in path)
        {
            fieldEvent.Transition(status, UserId, Now);
        }

        fieldEvent.Status.ShouldBe(EventStatus.Closed);
        fieldEvent.StatusHistory.Select(h => h.ToStatus).ShouldBe(path);
    }

    [Fact]
    public void AssignTo_AssignedEvent_TransfersToNewTechnicianAndRecordsIt()
    {
        var fieldEvent = NewEvent();
        var secondTechnician = Guid.NewGuid();
        fieldEvent.AssignTo(Guid.NewGuid(), UserId, Now);

        fieldEvent.AssignTo(secondTechnician, UserId, Now);

        fieldEvent.Status.ShouldBe(EventStatus.Assigned);
        fieldEvent.AssignedTechnicianId.ShouldBe(secondTechnician);
        fieldEvent.StatusHistory.Count.ShouldBe(2);
    }

    [Fact]
    public void AssignTo_ClosedEvent_ThrowsAndKeepsTechnician()
    {
        var fieldEvent = NewEvent();
        var technician = Guid.NewGuid();
        fieldEvent.AssignTo(technician, UserId, Now);
        fieldEvent.Transition(EventStatus.InProgress, technician, Now);
        fieldEvent.Transition(EventStatus.Closed, technician, Now);

        Should.Throw<InvalidStatusTransitionException>(() => fieldEvent.AssignTo(Guid.NewGuid(), UserId, Now));

        fieldEvent.AssignedTechnicianId.ShouldBe(technician);
    }

    private static FieldEvent NewEvent() =>
        FieldEvent.Receive(Guid.NewGuid(), "sensor-gateway", "src-1", "Pressure drop", null, "Pump station 4", Now);
}
