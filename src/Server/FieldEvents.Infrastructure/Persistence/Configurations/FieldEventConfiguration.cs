using FieldEvents.Contracts.Events;
using FieldEvents.Domain.Events;
using FieldEvents.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FieldEvents.Infrastructure.Persistence.Configurations;

public sealed class FieldEventConfiguration : IEntityTypeConfiguration<FieldEvent>
{
    public void Configure(EntityTypeBuilder<FieldEvent> builder)
    {
        // The Agent generates the id, so the database must not.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.SourceId).HasMaxLength(EventFieldLimits.SourceId);
        builder.Property(e => e.SourceEventId).HasMaxLength(EventFieldLimits.SourceEventId);
        builder.Property(e => e.Title).HasMaxLength(EventFieldLimits.Title);
        builder.Property(e => e.Description).HasMaxLength(EventFieldLimits.Description);
        builder.Property(e => e.Location).HasMaxLength(EventFieldLimits.Location);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(EventStatusColumn.MaxLength);
        builder.Property(e => e.Priority).HasConversion<string>().HasMaxLength(EventStatusColumn.MaxLength);

        builder.Navigation(e => e.StatusHistory).HasField("_statusHistory");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(e => e.AssignedTechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.Status);

        // A technician's list: the events assigned to them.
        builder.HasIndex(e => e.AssignedTechnicianId);
    }
}
