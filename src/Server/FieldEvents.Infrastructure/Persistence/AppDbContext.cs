using FieldEvents.Application.Common;
using FieldEvents.Domain.Events;
using FieldEvents.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<FieldEvent> Events => Set<FieldEvent>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
