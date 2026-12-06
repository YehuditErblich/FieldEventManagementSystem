using System.Net;
using System.Net.Http.Json;
using FieldEvents.Contracts.Events;
using FieldEvents.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FieldEvents.IntegrationTests.Ingestion;

public sealed class IngestionEndpointTests(ServerFactory factory) : IClassFixture<ServerFactory>
{
    [Fact]
    public async Task Ingest_SameEventTwice_StoresOneEvent()
    {
        var client = CreateClient(ServerFactory.AgentKey);
        var request = NewRequest();

        var first = await client.PostAsJsonAsync(IngestionApi.EventsRoute, request);
        var second = await client.PostAsJsonAsync(IngestionApi.EventsRoute, request);

        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountStoredAsync(request.EventId)).ShouldBe(1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-key")]
    public async Task Ingest_MissingOrWrongAgentKey_ReturnsUnauthorizedAndStoresNothing(string? agentKey)
    {
        var request = NewRequest();

        var response = await CreateClient(agentKey).PostAsJsonAsync(IngestionApi.EventsRoute, request);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await CountStoredAsync(request.EventId)).ShouldBe(0);
    }

    [Fact]
    public async Task Ingest_InvalidEvent_ReturnsBadRequestAndStoresNothing()
    {
        var request = NewRequest() with { Title = string.Empty };

        var response = await CreateClient(ServerFactory.AgentKey).PostAsJsonAsync(IngestionApi.EventsRoute, request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CountStoredAsync(request.EventId)).ShouldBe(0);
    }

    private static IngestEventRequest NewRequest() => new(
        Guid.NewGuid(),
        "sensor-gateway",
        Guid.NewGuid().ToString(),
        "Pressure drop",
        "Pressure below threshold",
        "Pump station 4",
        DateTimeOffset.UtcNow);

    private HttpClient CreateClient(string? agentKey)
    {
        var client = factory.CreateClient();
        if (agentKey is not null)
        {
            client.DefaultRequestHeaders.Add(IngestionApi.ApiKeyHeader, agentKey);
        }

        return client;
    }

    private async Task<int> CountStoredAsync(Guid eventId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Events.CountAsync(e => e.Id == eventId);
    }
}
