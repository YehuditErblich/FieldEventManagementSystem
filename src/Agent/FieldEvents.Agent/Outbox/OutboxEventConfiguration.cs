using FieldEvents.Contracts.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FieldEvents.Agent.Outbox;

public sealed class OutboxEventConfiguration : IEntityTypeConfiguration<OutboxEvent>
{
    private const int StatusMaxLength = 20;
    private const int LastErrorMaxLength = 500;

    public void Configure(EntityTypeBuilder<OutboxEvent> builder)
    {
        builder.ToTable("OutboxEvents");
        builder.HasKey(e => e.EventId);
        builder.Property(e => e.EventId).ValueGeneratedNever();

        builder.Property(e => e.SourceId).HasMaxLength(EventFieldLimits.SourceId);
        builder.Property(e => e.SourceEventId).HasMaxLength(EventFieldLimits.SourceEventId);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(StatusMaxLength);
        builder.Property(e => e.LastError).HasMaxLength(LastErrorMaxLength);

        // A source that resends the same event must not create a second one.
        builder.HasIndex(e => new { e.SourceId, e.SourceEventId }).IsUnique();

        // The delivery query: pending events whose next attempt is due.
        builder.HasIndex(e => new { e.Status, e.NextAttemptAt });
    }
}
