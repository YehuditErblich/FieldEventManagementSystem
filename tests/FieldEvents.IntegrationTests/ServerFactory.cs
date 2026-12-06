using System.Net.Http.Headers;
using System.Net.Http.Json;
using FieldEvents.Api.Controllers;
using FieldEvents.Application.Users;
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
    public const string DispatcherUserName = "test-dispatcher";
    public const string DispatcherPassword = "test-dispatcher-password";

    private static readonly string ConnectionString = TestDatabase.ConnectionString("FieldEvents_IntegrationTests");

    // Tests must never load the developer's secrets file, which points at the development database.
    public ServerFactory() => Environment.SetEnvironmentVariable(SecretsConfiguration.PathVariable, null);

    /// <summary>
    /// Recreates the database before the Server starts: like production, where migrations run before deployment,
    /// startup code (creating the bootstrap dispatcher) can rely on the schema being current.
    /// </summary>
    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public async Task<HttpClient> CreateDispatcherClientAsync()
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("api/auth/login", new LoginRequest(DispatcherUserName, DispatcherPassword));
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task<int> CountEventsAsync(Guid eventId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Events.CountAsync(e => e.Id == eventId);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("AgentAuth:ApiKey", AgentKey);
        builder.UseSetting("Jwt:SigningKey", "integration-tests-jwt-signing-key-0123456789abcdef");
        builder.UseSetting("Encryption:Key", Convert.ToBase64String(new byte[32]));
        builder.UseSetting("Vapid:PublicKey", "BKy9rkz4jrzUe3DSn5_aODsfaf_dBie5UD32oqvqPDy9h8hDPcKjWLAbLi7RkrhJHt9P63TLI2OP161zokqaw8w");
        builder.UseSetting("Vapid:PrivateKey", "vvANull4ulBhO9JRCx3ev-6Xb1vzXoXz7M7-bDZ4r7k");
        builder.UseSetting("BootstrapDispatcher:UserName", DispatcherUserName);
        builder.UseSetting("BootstrapDispatcher:Password", DispatcherPassword);
    }
}
