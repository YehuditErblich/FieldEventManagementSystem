using System.Net.Http.Json;
using FieldEvents.Application.Events;
using FieldEvents.Domain.Events;
using FieldEvents.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FieldEvents.IntegrationTests.Events;

/// <summary>The status history saved by the state machine is read back in order, with who made each change.</summary>
public sealed class EventHistoryTests(ServerFactory server) : IClassFixture<ServerFactory>
{
    [Fact]
    public async Task History_EventWithChanges_ReturnsThemOldestFirstWithUserName()
    {
        var eventId = await SaveEventWithChangesAsync(EventStatus.Assigned, EventStatus.Cancelled);
        var client = await server.CreateDispatcherClientAsync();

        var history = await client.GetFromJsonAsync<List<EventStatusHistoryResponse>>($"api/events/{eventId}/history");

        history.ShouldNotBeNull();
        history.Select(h => (h.FromStatus, h.ToStatus)).ShouldBe([("New", "Assigned"), ("Assigned", "Cancelled")]);
        history.ShouldAllBe(h => h.ChangedBy == ServerFactory.DispatcherUserName);
    }

    [Fact]
    public async Task History_UnknownEvent_ReturnsEmptyList()
    {
        var client = await server.CreateDispatcherClientAsync();

        var history = await client.GetFromJsonAsync<List<EventStatusHistoryResponse>>($"api/events/{Guid.NewGuid()}/history");

        history.ShouldBeEmpty();
    }

    private async Task<Guid> SaveEventWithChangesAsync(params EventStatus[] path)
    {
        using var scope = server.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dispatcherId = await db.Users.Where(u => u.UserName == ServerFactory.DispatcherUserName).Select(u => u.Id).SingleAsync();
        var fieldEvent = FieldEvent.Receive(Guid.NewGuid(), "test", Guid.NewGuid().ToString(), "Leak", null, "Site 1", DateTimeOffset.UtcNow);

        var changedAt = DateTimeOffset.UtcNow;
        foreach (var status in path)
        {
            changedAt = changedAt.AddMinutes(1);
            fieldEvent.Transition(status, dispatcherId, changedAt);
        }

        db.Events.Add(fieldEvent);
        await db.SaveChangesAsync();
        return fieldEvent.Id;
    }
}
