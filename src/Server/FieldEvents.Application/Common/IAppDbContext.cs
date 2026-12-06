using FieldEvents.Domain.Events;
using FieldEvents.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Application.Common;

public interface IAppDbContext
{
    DbSet<FieldEvent> Events { get; }

    DbSet<User> Users { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
