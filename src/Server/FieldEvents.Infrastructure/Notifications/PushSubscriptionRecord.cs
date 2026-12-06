namespace FieldEvents.Infrastructure.Notifications;

/// <summary>
/// One browser's Web Push subscription; a user has one per device. <see cref="P256dh"/> and <see cref="Auth"/> hold
/// AES-GCM ciphertext: with them anyone could encrypt messages to that browser.
/// </summary>
public sealed class PushSubscriptionRecord
{
    public long Id { get; set; }

    public Guid UserId { get; set; }

    public string Endpoint { get; set; } = string.Empty;

    public string P256dh { get; set; } = string.Empty;

    public string Auth { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
