using System.Net;
using FieldEvents.Agent.Delivery;
using Shouldly;

namespace FieldEvents.UnitTests.Agent;

public sealed class DeliveryResultClassifierTests
{
    [Theory]
    [InlineData(HttpStatusCode.OK, DeliveryResult.Delivered)]
    [InlineData(HttpStatusCode.Created, DeliveryResult.Delivered)]
    [InlineData(HttpStatusCode.BadRequest, DeliveryResult.Permanent)]
    [InlineData(HttpStatusCode.Unauthorized, DeliveryResult.Permanent)]
    [InlineData(HttpStatusCode.RequestTimeout, DeliveryResult.Transient)]
    [InlineData(HttpStatusCode.TooManyRequests, DeliveryResult.Transient)]
    [InlineData(HttpStatusCode.InternalServerError, DeliveryResult.Transient)]
    [InlineData(HttpStatusCode.ServiceUnavailable, DeliveryResult.Transient)]
    public void Classify_StatusCode_MapsToExpectedResult(HttpStatusCode statusCode, DeliveryResult expected) =>
        DeliveryResultClassifier.Classify(statusCode).ShouldBe(expected);
}
