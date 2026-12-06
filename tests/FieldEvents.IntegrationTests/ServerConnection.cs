namespace FieldEvents.IntegrationTests;

/// <summary>Sits between the Agent and the in-memory Server, so a test can take the Server down and bring it back.</summary>
public sealed class ServerConnection : HttpMessageHandler
{
    private HttpMessageInvoker? _server;

    public void Connect(HttpMessageHandler server) => _server = new HttpMessageInvoker(server);

    public void Disconnect() => _server = null;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        _server?.SendAsync(request, cancellationToken)
        ?? Task.FromException<HttpResponseMessage>(new HttpRequestException("The Server is down."));

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _server?.Dispose();
        }

        base.Dispose(disposing);
    }
}
