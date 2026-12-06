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
    public async Task Accept_ServerUp_DeliversImmediatelyWithoutWaitingForPoll()
    {
        // The test clock never moves here, so the poll timer cannot fire: only the ingestion signal can trigger delivery.
        var eventId = await AcceptAsync(SourceClient(AgentFactory.SourceKey), NewSourceEvent());

        (await Eventually.TrueAsync(async () => await _server.CountEventsAsync(eventId) == 1)).ShouldBeTrue();
        (await Eventually.TrueAsync(async () => (await _agent.FindOutboxEventAsync(eventId)).Status == OutboxStatus.Delivered))
            .ShouldBeTrue();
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
    public async Task Deliver_ServerDownThenBackUp_EventArrivesExactlyOnce()
    {
        _agent.ServerConnection.Disconnect();

        var eventId = await AcceptAsync(SourceClient(AgentFactory.SourceKey), NewSourceEvent());

        (await Eventually.TrueAsync(async () => (await _agent.FindOutboxEventAsync(eventId)).AttemptCount == 1)).ShouldBeTrue();
        (await _agent.FindOutboxEventAsync(eventId)).Status.ShouldBe(OutboxStatus.Pending);
        (await _server.CountEventsAsync(eventId)).ShouldBe(0);

        _agent.ServerConnection.Connect(_server.Server.CreateHandler());

        // Moving the clock lets the poll fire and the retry delay pass.
        var delivered = await Eventually.TrueAsync(
            async () => (await _agent.FindOutboxEventAsync(eventId)).Status == OutboxStatus.Delivered,
            betweenChecks: () => _agent.Clock.Advance(AgentFactory.PollInterval));

        delivered.ShouldBeTrue();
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
