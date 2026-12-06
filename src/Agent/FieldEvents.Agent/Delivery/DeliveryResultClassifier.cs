using System.Net;

namespace FieldEvents.Agent.Delivery;

/// <summary>Decides from the Server's status code whether a delivery is done, worth retrying, or hopeless.</summary>
public static class DeliveryResultClassifier
{
    public static DeliveryResult Classify(HttpStatusCode statusCode) => (int)statusCode switch
    {
        >= 200 and < 300 => DeliveryResult.Delivered,
        // 408 and 429 mean "not now", not "never".
        (int)HttpStatusCode.RequestTimeout or (int)HttpStatusCode.TooManyRequests => DeliveryResult.Transient,
        >= 400 and < 500 => DeliveryResult.Permanent,
        _ => DeliveryResult.Transient,
    };
}
