using FieldEvents.Agent.Delivery;
using FieldEvents.Agent.Outbox;
using FieldEvents.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace FieldEvents.IntegrationTests;

/// <summary>
/// Runs the real Agent against a dedicated test database. Time is controlled by <see cref="Clock"/>, and the Agent
/// reaches the Server only through <see cref="ServerConnection"/>, so tests decide when delivery runs and whether
/// the Server is up.
/// </summary>
public sealed class AgentFactory : WebApplicationFactory<DeliveryWorker>, IAsyncLifetime
{
    public const string SourceId = "sensor-gateway";
    public const string SourceKey = "integration-tests-source-key";

    // The background loop ticks only when the test clock passes this interval, so it never runs on its own in tests.
    private const string PollIntervalLongerThanAnyTest = "1.00:00:00";

    public AgentFactory() => Environment.SetEnvironmentVariable(SecretsConfiguration.PathVariable, null);

    public FakeTimeProvider Clock { get; } = new();

    public ServerConnection ServerConnection { get; } = new();

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public Task DeliverDueEventsAsync() =>
        Services.GetRequiredService<DeliveryWorker>().DeliverDueEventsAsync(CancellationToken.None);

    public async Task<OutboxEvent> FindOutboxEventAsync(Guid eventId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentDbContext>();
        return await db.OutboxEvents.AsNoTracking().SingleAsync(e => e.EventId == eventId);
    }

    public async Task<int> CountOutboxEventsAsync(string sourceEventId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentDbContext>();
        return await db.OutboxEvents.CountAsync(e => e.SourceEventId == sourceEventId);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Agent", TestDatabase.ConnectionString("FieldEventsAgent_IntegrationTests"));
        builder.UseSetting("AgentAuth:ApiKey", ServerFactory.AgentKey);
        builder.UseSetting($"Sources:Registered:{SourceId}:KeyHash", Convert.ToBase64String(ApiKeys.Hash(SourceKey)));
        builder.UseSetting("Delivery:PollInterval", PollIntervalLongerThanAnyTest);

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddHttpClient<ServerClient>().ConfigurePrimaryHttpMessageHandler(() => ServerConnection);
        });
    }
}
