namespace FieldEvents.Agent.Outbox;

public enum OutboxStatus
{
    Pending,
    Delivered,
    Failed,
}
