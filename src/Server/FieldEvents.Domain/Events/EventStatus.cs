namespace FieldEvents.Domain.Events;

public enum EventStatus
{
    New,
    Assigned,
    InProgress,
    WaitingForInfo,
    Closed,
    Cancelled,
}
