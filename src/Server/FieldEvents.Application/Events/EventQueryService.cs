using FieldEvents.Application.Common;
using FieldEvents.Domain.Events;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Application.Events;

public sealed class EventQueryService(IAppDbContext db)
{
    public const int MaxPageSize = 100;

    private static readonly EventStatus[] FinalStatuses = [EventStatus.Closed, EventStatus.Cancelled];

    /// <summary>
    /// Events still being handled, newest first. Events received at the same moment are ordered by id, so the order
    /// is the same on every request and no event falls between two pages.
    /// </summary>
    public async Task<IReadOnlyList<EventResponse>> ListActiveAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = (Math.Max(page, 1) - 1) * size;

        return await db.Events
            .AsNoTracking()
            .Where(e => !FinalStatuses.Contains(e.Status))
            .OrderByDescending(e => e.ReceivedAt)
            .ThenByDescending(e => e.Id)
            .Skip(skip)
            .Take(size)
            .Select(EventMapping.Projection)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Every status change of one event, oldest first, with the name of the user who made it.
    /// Empty for an unknown event or one that has not changed since it arrived.
    /// </summary>
    public async Task<IReadOnlyList<EventStatusHistoryResponse>> GetHistoryAsync(Guid eventId, CancellationToken cancellationToken) =>
        await db.Events
            .AsNoTracking()
            .Where(e => e.Id == eventId)
            .SelectMany(e => e.StatusHistory)
            .Join(db.Users, h => h.ChangedByUserId, u => u.Id, (h, u) => new { Change = h, u.UserName })
            .OrderBy(x => x.Change.ChangedAt)
            .ThenBy(x => x.Change.Id)
            .Select(x => new EventStatusHistoryResponse(
                x.Change.FromStatus.ToString(), x.Change.ToStatus.ToString(), x.Change.ChangedAt, x.UserName))
            .ToListAsync(cancellationToken);
}
