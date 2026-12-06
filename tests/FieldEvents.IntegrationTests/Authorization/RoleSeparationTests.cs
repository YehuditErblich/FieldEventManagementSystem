using System.Net;
using Shouldly;

namespace FieldEvents.IntegrationTests.Authorization;

/// <summary>Permissions are enforced by the Server, not only hidden in the client.</summary>
public sealed class RoleSeparationTests(ServerFactory server) : IClassFixture<ServerFactory>
{
    [Fact]
    public async Task TechnicianEndpoint_CalledByDispatcher_ReturnsForbidden()
    {
        var client = await server.CreateDispatcherClientAsync();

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
}
