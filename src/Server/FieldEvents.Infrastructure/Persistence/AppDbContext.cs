using FieldEvents.Application.Common;
using FieldEvents.Domain.Events;
using FieldEvents.Domain.Users;
using FieldEvents.Infrastructure.Notifications;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<FieldEvent> Events => Set<FieldEvent>();

    public DbSet<User> Users => Set<User>();

    /// <summary>Used only by the Infrastructure push store, so it is not part of <see cref="IAppDbContext"/>.</summary>
    public DbSet<PushSubscriptionRecord> PushSubscriptions => Set<PushSubscriptionRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
