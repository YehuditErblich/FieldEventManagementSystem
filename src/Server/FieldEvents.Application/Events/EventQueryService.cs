using FieldEvents.Application.Common;
using FieldEvents.Domain.Events;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Application.Events;

public sealed class EventQueryService(IAppDbContext db)
{
    public const int MaxPageSize = 100;

    private static readonly EventStatus[] FinalStatuses = [EventStatus.Closed, EventStatus.Cancelled];

    /// <summary>Events still being handled, newest first.</summary>
    public async Task<IReadOnlyList<EventResponse>> ListActiveAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = (Math.Max(page, 1) - 1) * size;

        return await db.Events
            .AsNoTracking()
            .Where(e => !FinalStatuses.Contains(e.Status))
            .OrderByDescending(e => e.ReceivedAt)
            .Skip(skip)
            .Take(size)
            .Select(EventMapping.Projection)
            .ToListAsync(cancellationToken);
    }
}
