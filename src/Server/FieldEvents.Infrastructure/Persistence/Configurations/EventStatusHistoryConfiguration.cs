using FieldEvents.Domain.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FieldEvents.Infrastructure.Persistence.Configurations;

public sealed class EventStatusHistoryConfiguration : IEntityTypeConfiguration<EventStatusHistory>
{
    public void Configure(EntityTypeBuilder<EventStatusHistory> builder)
    {
        builder.ToTable("EventStatusHistory");

        builder.Property(h => h.FromStatus).HasConversion<string>().HasMaxLength(EventStatusColumn.MaxLength);
        builder.Property(h => h.ToStatus).HasConversion<string>().HasMaxLength(EventStatusColumn.MaxLength);

        builder.HasOne<FieldEvent>()
            .WithMany(e => e.StatusHistory)
            .HasForeignKey(h => h.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(h => h.EventId);
    }
}
