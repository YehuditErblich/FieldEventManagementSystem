namespace FieldEvents.Application.Notifications;

/// <summary>A browser's Web Push subscription; one per device. <see cref="P256dh"/> and <see cref="Auth"/> are stored encrypted.</summary>
public sealed record PushSubscription(string Endpoint, string P256dh, string Auth);
