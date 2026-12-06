namespace FieldEvents.Infrastructure.Persistence.Configurations;

/// <summary>Status enums are stored as strings, so history rows are readable directly in SQL.</summary>
internal static class EventStatusColumn
{
    public const int MaxLength = 20;
}
