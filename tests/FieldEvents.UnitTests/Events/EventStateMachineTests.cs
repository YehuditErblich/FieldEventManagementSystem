using FieldEvents.Domain.Events;
using Shouldly;

namespace FieldEvents.UnitTests.Events;

public sealed class EventStateMachineTests
{
    private static readonly HashSet<(EventStatus From, EventStatus To)> Allowed =
    [
        (EventStatus.New, EventStatus.Assigned),
        (EventStatus.New, EventStatus.Cancelled),
        (EventStatus.Assigned, EventStatus.InProgress),
        (EventStatus.Assigned, EventStatus.Assigned),
        (EventStatus.Assigned, EventStatus.Cancelled),
        (EventStatus.InProgress, EventStatus.WaitingForInfo),
        (EventStatus.InProgress, EventStatus.Closed),
        (EventStatus.InProgress, EventStatus.Cancelled),
        (EventStatus.WaitingForInfo, EventStatus.InProgress),
        (EventStatus.WaitingForInfo, EventStatus.Cancelled),
    ];

    // The expected table is written out independently of the production table, so a wrong change there fails here.
    public static TheoryData<EventStatus, EventStatus> AllowedTransitions() => ToTheoryData(Allowed.Contains);

    public static TheoryData<EventStatus, EventStatus> DisallowedTransitions() => ToTheoryData(pair => !Allowed.Contains(pair));

    [Theory]
    [MemberData(nameof(AllowedTransitions))]
    public void CanTransition_AllowedPair_ReturnsTrue(EventStatus from, EventStatus to) =>
        EventStateMachine.CanTransition(from, to).ShouldBeTrue();

    [Theory]
    [MemberData(nameof(DisallowedTransitions))]
    public void CanTransition_DisallowedPair_ReturnsFalse(EventStatus from, EventStatus to) =>
        EventStateMachine.CanTransition(from, to).ShouldBeFalse();

    private static TheoryData<EventStatus, EventStatus> ToTheoryData(Func<(EventStatus, EventStatus), bool> include)
    {
        var data = new TheoryData<EventStatus, EventStatus>();
        foreach (var from in Enum.GetValues<EventStatus>())
        {
            foreach (var to in Enum.GetValues<EventStatus>().Where(to => include((from, to))))
            {
                data.Add(from, to);
            }
        }

        return data;
    }
}
