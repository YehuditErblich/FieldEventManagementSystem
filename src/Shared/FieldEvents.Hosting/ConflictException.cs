namespace FieldEvents.Hosting;

/// <summary>An expected failure: the request contradicts data that already exists. Mapped to 409.</summary>
public sealed class ConflictException(string message) : Exception(message);
