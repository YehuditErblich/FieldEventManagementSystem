using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FieldEvents.Agent.Ingestion;
using FieldEvents.Api.Realtime;
using FieldEvents.Application.Events;
using FieldEvents.Application.Users;
using FieldEvents.Contracts.Events;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Shouldly;

namespace FieldEvents.IntegrationTests.Flow;

/// <summary>The implemented flow end to end: source -> Agent -> Server -> SQL Server -> dispatcher notified in real time.</summary>
public sealed class EndToEndFlowTests : IClassFixture<AgentFactory>, IClassFixture<ServerFactory>
{
    private static readonly TimeSpan NotificationTimeout = TimeSpan.FromSeconds(10);

    private readonly AgentFactory _agent;
    private readonly ServerFactory _server;

    public EndToEndFlowTests(AgentFactory agent, ServerFactory server)
    {
        _agent = agent;
        _server = server;
        _agent.ServerConnection.Connect(server.Server.CreateHandler());
    }

    [Fact]
    public async Task SourceReportsEvent_ConnectedDispatcher_ReceivesItInRealTimeAndInTheList()
    {
        var token = await LoginAsync(ServerFactory.DispatcherUserName, ServerFactory.DispatcherPassword);
        var received = new TaskCompletionSource<EventResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var hub = await ConnectToHubAsync(token, received);
        var sourceEvent = new SourceEvent(Guid.NewGuid().ToString(), "Pressure drop", "Pressure below threshold", "Pump station 4");

        var accepted = await SourceClient().PostAsJsonAsync(IngestionEndpoint.Route, sourceEvent);

        accepted.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var eventId = (await accepted.Content.ReadFromJsonAsync<AcceptedEventResponse>())!.EventId;
        var notified = await received.Task.WaitAsync(NotificationTimeout);
        notified.ShouldSatisfyAllConditions(
            () => notified.Id.ShouldBe(eventId),
            () => notified.Title.ShouldBe(sourceEvent.Title),
            () => notified.Status.ShouldBe("New"));
        (await ListActiveEventsAsync(token)).ShouldContain(e => e.Id == eventId);
    }

    [Fact]
    public async Task ReportManually_ConnectedDispatcher_ReceivesItInRealTimeAndInTheList()
    {
        var token = await LoginAsync(ServerFactory.DispatcherUserName, ServerFactory.DispatcherPassword);
        var received = new TaskCompletionSource<EventResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var hub = await ConnectToHubAsync(token, received);

        var response = await DispatcherClient(token).PostAsJsonAsync("api/events", new ManualEventRequest("Gas smell", null, "Main street 12"));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var eventId = (await response.Content.ReadFromJsonAsync<ReportedEventResponse>())!.EventId;
        var notified = await received.Task.WaitAsync(NotificationTimeout);
        notified.ShouldSatisfyAllConditions(
            () => notified.Id.ShouldBe(eventId),
            () => notified.SourceId.ShouldBe(ManualReportService.SourceId));
        (await ListActiveEventsAsync(token)).ShouldContain(e => e.Id == eventId);
    }

    [Fact]
    public async Task ReportManually_EmptyTitle_ReturnsBadRequest()
    {
        var token = await LoginAsync(ServerFactory.DispatcherUserName, ServerFactory.DispatcherPassword);

        var response = await DispatcherClient(token).PostAsJsonAsync("api/events", new ManualEventRequest(string.Empty, null, "Main street 12"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ReportManually_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _server.CreateClient().PostAsJsonAsync("api/events", new ManualEventRequest("Gas smell", null, "Main street 12"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var response = await _server.CreateClient().PostAsJsonAsync(
            "api/auth/login", new LoginRequest(ServerFactory.DispatcherUserName, "wrong-password"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ListEvents_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _server.CreateClient().GetAsync("api/events");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ListEvents_WithAgentKeyInsteadOfUserToken_ReturnsUnauthorized()
    {
        var client = _server.CreateClient();
        client.DefaultRequestHeaders.Add(IngestionApi.ApiKeyHeader, ServerFactory.AgentKey);

        var response = await client.GetAsync("api/events");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private async Task<string> LoginAsync(string userName, string password)
    {
        var response = await _server.CreateClient().PostAsJsonAsync("api/auth/login", new LoginRequest(userName, password));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<LoginResponse>())!.AccessToken;
    }

    private async Task<HubConnection> ConnectToHubAsync(string token, TaskCompletionSource<EventResponse> received)
    {
        // The in-memory test server has no real sockets, so the client uses long polling over the test handler.
        var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(_server.Server.BaseAddress, HubMessages.Route), options =>
            {
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                options.HttpMessageHandlerFactory = _ => _server.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
            })
            .Build();

        hub.On<EventResponse>(HubMessages.EventCreated, fieldEvent => received.TrySetResult(fieldEvent));
        await hub.StartAsync();
        return hub;
    }

    private async Task<IReadOnlyList<EventResponse>> ListActiveEventsAsync(string token) =>
        (await DispatcherClient(token).GetFromJsonAsync<List<EventResponse>>("api/events"))!;

    private HttpClient DispatcherClient(string token)
    {
        var client = _server.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private HttpClient SourceClient()
    {
        var client = _agent.CreateClient();
        client.DefaultRequestHeaders.Add(SourceKeyAuthenticationHandler.ApiKeyHeader, AgentFactory.SourceKey);
        return client;
    }
}
