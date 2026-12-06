using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FieldEvents.Application.Users;
using Shouldly;

namespace FieldEvents.IntegrationTests.Authorization;

/// <summary>Permissions are enforced by the Server, not only hidden in the client.</summary>
public sealed class RoleSeparationTests(ServerFactory server) : IClassFixture<ServerFactory>
{
    [Fact]
    public async Task TechnicianEndpoint_CalledByDispatcher_ReturnsForbidden()
    {
        var client = await DispatcherClientAsync();

        var response = await client.GetAsync("api/technician/events");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("api/events")]
    [InlineData("api/technicians")]
    [InlineData("api/technician/events")]
    public async Task UserEndpoint_WithoutToken_ReturnsUnauthorized(string route)
    {
        var response = await server.CreateClient().GetAsync(route);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private async Task<HttpClient> DispatcherClientAsync()
    {
        var client = server.CreateClient();
        var login = await client.PostAsJsonAsync(
            "api/auth/login", new LoginRequest(ServerFactory.DispatcherUserName, ServerFactory.DispatcherPassword));
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
