using System.Net.Http.Json;
using FieldEvents.Contracts.Events;

namespace FieldEvents.Agent.Delivery;

/// <summary>Typed HTTP client to the Server. Base address, Agent key header and timeout are set at registration.</summary>
public sealed class ServerClient(HttpClient httpClient)
{
    public async Task<(DeliveryResult Result, string? Error)> SendAsync(IngestEventRequest request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(IngestionApi.EventsRoute, request, cancellationToken);
            var result = DeliveryResultClassifier.Classify(response.StatusCode);
            return (result, result == DeliveryResult.Delivered ? null : $"Server returned {(int)response.StatusCode}.");
        }
        catch (HttpRequestException exception)
        {
            return (DeliveryResult.Transient, $"Server unreachable: {exception.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (DeliveryResult.Transient, "Server did not respond in time.");
        }
    }
}
