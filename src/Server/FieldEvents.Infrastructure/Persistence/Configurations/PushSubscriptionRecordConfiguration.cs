using FieldEvents.Application.Notifications;
using FieldEvents.Domain.Users;
using FieldEvents.Infrastructure.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FieldEvents.Infrastructure.Persistence.Configurations;

public sealed class PushSubscriptionRecordConfiguration : IEntityTypeConfiguration<PushSubscriptionRecord>
{
    // Endpoint length stays under SQL Server's 1700-byte limit for an indexed column (nvarchar = 2 bytes per character).
    // An encrypted key is Base64 of nonce + tag + key, so 200 fits the longest key the validator accepts.
    private const int EncryptedKeyMaxLength = 200;

    public void Configure(EntityTypeBuilder<PushSubscriptionRecord> builder)
    {
        builder.ToTable("PushSubscriptions");

        builder.Property(s => s.Endpoint).HasMaxLength(PushSubscriptionValidator.EndpointMaxLength);
        builder.Property(s => s.P256dh).HasMaxLength(EncryptedKeyMaxLength);
        builder.Property(s => s.Auth).HasMaxLength(EncryptedKeyMaxLength);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // The endpoint identifies one browser; subscribing again from it updates the row instead of adding one.
        builder.HasIndex(s => s.Endpoint).IsUnique();
        builder.HasIndex(s => s.UserId);
    }
}
