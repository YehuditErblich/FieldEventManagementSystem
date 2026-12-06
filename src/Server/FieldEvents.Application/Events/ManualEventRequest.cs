namespace FieldEvents.Application.Events;

/// <summary>An event reported by hand by a signed-in dispatcher, instead of by an external source.</summary>
public sealed record ManualEventRequest(string Title, string? Description, string Location);
