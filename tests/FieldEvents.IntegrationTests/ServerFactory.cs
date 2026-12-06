using FieldEvents.Api.Controllers;
using FieldEvents.Hosting;
using FieldEvents.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FieldEvents.IntegrationTests;

/// <summary>Runs the real Server against a dedicated test database that is recreated for every test run.</summary>
public sealed class ServerFactory : WebApplicationFactory<IngestionController>, IAsyncLifetime
{
    public const string AgentKey = "integration-tests-agent-key-0123456789abcdef";

    // Tests must never load the developer's secrets file, which points at the development database.
    public ServerFactory() => Environment.SetEnvironmentVariable(SecretsConfiguration.PathVariable, null);

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public async Task<int> CountEventsAsync(Guid eventId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Events.CountAsync(e => e.Id == eventId);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", TestDatabase.ConnectionString("FieldEvents_IntegrationTests"));
        builder.UseSetting("AgentAuth:ApiKey", AgentKey);
    }
}
