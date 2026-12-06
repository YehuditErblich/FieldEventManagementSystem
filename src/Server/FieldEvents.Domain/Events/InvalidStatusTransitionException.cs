namespace FieldEvents.Domain.Events;

public sealed class InvalidStatusTransitionException(EventStatus from, EventStatus to)
    : InvalidOperationException($"An event cannot move from {from} to {to}.")
{
    public EventStatus From { get; } = from;

    public EventStatus To { get; } = to;
}
