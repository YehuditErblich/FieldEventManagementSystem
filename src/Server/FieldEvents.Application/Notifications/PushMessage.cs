namespace FieldEvents.Application.Notifications;

/// <summary>What the operating system shows; <see cref="Url"/> is where a click on the notification navigates.</summary>
public sealed record PushMessage(string Title, string Body, string Url);
