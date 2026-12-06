namespace FieldEvents.Api.Realtime;

/// <summary>Hub route and message names, defined once and used by the sender, the client, and the tests.</summary>
public static class HubMessages
{
    public const string Route = "/hubs/events";
    public const string EventCreated = "EventCreated";
}
