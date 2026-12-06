using FieldEvents.Domain.Events;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Application.Common;

public interface IAppDbContext
{
    DbSet<FieldEvent> Events { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
