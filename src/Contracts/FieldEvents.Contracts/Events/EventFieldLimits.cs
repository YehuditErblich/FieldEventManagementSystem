namespace FieldEvents.Contracts.Events;

/// <summary>
/// Maximum field lengths shared by Agent validation, Server validation, and database columns,
/// so an event accepted by the Agent is never rejected by the Server for its size.
/// </summary>
public static class EventFieldLimits
{
    public const int SourceId = 50;
    public const int SourceEventId = 100;
    public const int Title = 200;
    public const int Description = 2000;
    public const int Location = 300;
}
