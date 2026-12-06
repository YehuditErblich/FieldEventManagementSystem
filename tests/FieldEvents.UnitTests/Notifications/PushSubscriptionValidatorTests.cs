using FieldEvents.Application.Notifications;
using Shouldly;

namespace FieldEvents.UnitTests.Notifications;

public sealed class PushSubscriptionValidatorTests
{
    private const string P256dh = "BNcRdreALRFXTkOOUHK1EtK2wtaz5Ry4YfYCA_0QTpQtUbVlUls0VJXg7A8u-Ts1XbjhazAkj7I99e8QcYP7DkM";
    private const string Auth = "tBHItJI5svbpez7KI4CCXg";

    private readonly PushSubscriptionValidator _validator = new();

    [Fact]
    public void Validate_BrowserSubscription_IsValid()
    {
        var subscription = new PushSubscription("https://fcm.googleapis.com/fcm/send/abc123", P256dh, Auth);

        _validator.Validate(subscription).IsValid.ShouldBeTrue();
    }

    // The Server sends HTTP requests to the endpoint, so anything but an absolute HTTPS URL is refused.
    [Theory]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("http://push.example.com/abc")]
    [InlineData("file:///c:/windows/win.ini")]
    [InlineData("/relative/path")]
    public void Validate_EndpointNotAbsoluteHttps_IsInvalid(string endpoint)
    {
        _validator.Validate(new PushSubscription(endpoint, P256dh, Auth)).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData("", Auth)]
    [InlineData(P256dh, "")]
    public void Validate_MissingKey_IsInvalid(string p256dh, string auth)
    {
        _validator.Validate(new PushSubscription("https://push.example.com/abc", p256dh, auth)).IsValid.ShouldBeFalse();
    }
}
