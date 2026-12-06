using System.Net;
using System.Net.Http.Json;
using FieldEvents.Agent.Ingestion;
using FieldEvents.Agent.Outbox;
using Shouldly;

namespace FieldEvents.IntegrationTests.Agent;

/// <summary>The Agent side of the flow: a source reports an event, and the Agent delivers it to the Server exactly once.</summary>
public sealed class AgentFlowTests : IClassFixture<AgentFactory>, IClassFixture<ServerFactory>
{
    private readonly AgentFactory _agent;
    private readonly ServerFactory _server;

    public AgentFlowTests(AgentFactory agent, ServerFactory server)
    {
        _agent = agent;
        _server = server;
        _agent.ServerConnection.Connect(server.Server.CreateHandler());
    }

    [Fact]
    public async Task Accept_ValidEvent_ReturnsAcceptedAndStoresPendingInOutbox()
    {
        var response = await SourceClient(AgentFactory.SourceKey).PostAsJsonAsync(IngestionEndpoint.Route, NewSourceEvent());

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var accepted = await response.Content.ReadFromJsonAsync<AcceptedEventResponse>();
        (await _agent.FindOutboxEventAsync(accepted!.EventId)).Status.ShouldBe(OutboxStatus.Pending);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-key")]
    public async Task Accept_MissingOrWrongSourceKey_ReturnsUnauthorizedAndStoresNothing(string? sourceKey)
    {
        var sourceEvent = NewSourceEvent();

        var response = await SourceClient(sourceKey).PostAsJsonAsync(IngestionEndpoint.Route, sourceEvent);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await _agent.CountOutboxEventsAsync(sourceEvent.SourceEventId)).ShouldBe(0);
    }

    [Fact]
    public async Task Accept_InvalidEvent_ReturnsBadRequestAndStoresNothing()
    {
        var sourceEvent = NewSourceEvent() with { Title = string.Empty };

        var response = await SourceClient(AgentFactory.SourceKey).PostAsJsonAsync(IngestionEndpoint.Route, sourceEvent);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await _agent.CountOutboxEventsAsync(sourceEvent.SourceEventId)).ShouldBe(0);
    }

    [Fact]
    public async Task Accept_SourceResendsSameEvent_ReturnsSameEventIdAndStoresOnce()
    {
        var client = SourceClient(AgentFactory.SourceKey);
        var sourceEvent = NewSourceEvent();

        var first = await AcceptAsync(client, sourceEvent);
        var second = await AcceptAsync(client, sourceEvent);

        second.ShouldBe(first);
        (await _agent.CountOutboxEventsAsync(sourceEvent.SourceEventId)).ShouldBe(1);
    }

    [Fact]
    public async Task Accept_SameSourceEventIdWithDifferentContent_ReturnsConflict()
    {
        var client = SourceClient(AgentFactory.SourceKey);
        var sourceEvent = NewSourceEvent();
        await AcceptAsync(client, sourceEvent);

        var response = await client.PostAsJsonAsync(IngestionEndpoint.Route, sourceEvent with { Title = "Changed title" });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Deliver_ServerUp_EventStoredOnServerAndMarkedDelivered()
    {
        var eventId = await AcceptAsync(SourceClient(AgentFactory.SourceKey), NewSourceEvent());

        await _agent.DeliverDueEventsAsync();

        (await _server.CountEventsAsync(eventId)).ShouldBe(1);
        (await _agent.FindOutboxEventAsync(eventId)).Status.ShouldBe(OutboxStatus.Delivered);
    }

    [Fact]
    public async Task Deliver_ServerDownThenBackUp_EventArrivesExactlyOnce()
    {
        var eventId = await AcceptAsync(SourceClient(AgentFactory.SourceKey), NewSourceEvent());

        _agent.ServerConnection.Disconnect();
        await _agent.DeliverDueEventsAsync();

        var waiting = await _agent.FindOutboxEventAsync(eventId);
        waiting.Status.ShouldBe(OutboxStatus.Pending);
        waiting.AttemptCount.ShouldBe(1);
        (await _server.CountEventsAsync(eventId)).ShouldBe(0);

        _agent.ServerConnection.Connect(_server.Server.CreateHandler());
        _agent.Clock.Advance(waiting.NextAttemptAt - _agent.Clock.GetUtcNow());
        await _agent.DeliverDueEventsAsync();
        await _agent.DeliverDueEventsAsync();

        (await _agent.FindOutboxEventAsync(eventId)).Status.ShouldBe(OutboxStatus.Delivered);
        (await _server.CountEventsAsync(eventId)).ShouldBe(1);
    }

    private static SourceEvent NewSourceEvent() =>
        new(Guid.NewGuid().ToString(), "Pressure drop", "Pressure below threshold", "Pump station 4");

    private static async Task<Guid> AcceptAsync(HttpClient client, SourceEvent sourceEvent)
    {
        var response = await client.PostAsJsonAsync(IngestionEndpoint.Route, sourceEvent);
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        return (await response.Content.ReadFromJsonAsync<AcceptedEventResponse>())!.EventId;
    }

    private HttpClient SourceClient(string? sourceKey)
    {
        var client = _agent.CreateClient();
        if (sourceKey is not null)
        {
            client.DefaultRequestHeaders.Add(SourceKeyAuthenticationHandler.ApiKeyHeader, sourceKey);
        }

        return client;
    }
}
