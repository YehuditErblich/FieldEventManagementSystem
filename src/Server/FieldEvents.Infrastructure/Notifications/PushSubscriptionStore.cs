using FieldEvents.Application.Notifications;
using FieldEvents.Infrastructure.Persistence;
using FieldEvents.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Infrastructure.Notifications;

/// <summary>Stores one subscription per browser; the push keys are encrypted before they reach the database.</summary>
public sealed class PushSubscriptionStore(AppDbContext db, AesGcmEncryptor encryptor, TimeProvider timeProvider)
    : IPushSubscriptionStore
{
    public async Task SaveAsync(Guid userId, PushSubscription subscription, CancellationToken cancellationToken)
    {
        var record = await db.PushSubscriptions.SingleOrDefaultAsync(s => s.Endpoint == subscription.Endpoint, cancellationToken);
        if (record is null)
        {
            record = new PushSubscriptionRecord { Endpoint = subscription.Endpoint, CreatedAt = timeProvider.GetUtcNow() };
            db.PushSubscriptions.Add(record);
        }

        // A browser that is now used by another user belongs to that user.
        record.UserId = userId;
        record.P256dh = encryptor.Encrypt(subscription.P256dh);
        record.Auth = encryptor.Encrypt(subscription.Auth);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PushSubscription>> ListForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var records = await db.PushSubscriptions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .ToListAsync(cancellationToken);

        return records
            .Select(r => new PushSubscription(r.Endpoint, encryptor.Decrypt(r.P256dh), encryptor.Decrypt(r.Auth)))
            .ToList();
    }

    public async Task RemoveAsync(string endpoint, CancellationToken cancellationToken) =>
        await db.PushSubscriptions.Where(s => s.Endpoint == endpoint).ExecuteDeleteAsync(cancellationToken);
}
