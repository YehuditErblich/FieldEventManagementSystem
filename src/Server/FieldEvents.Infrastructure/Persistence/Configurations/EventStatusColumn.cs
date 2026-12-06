namespace FieldEvents.Infrastructure.Persistence.Configurations;

/// <summary>Event enums (status, priority) are stored as strings, so rows are readable directly in SQL.</summary>
internal static class EventStatusColumn
{
    public const int MaxLength = 20;
}
