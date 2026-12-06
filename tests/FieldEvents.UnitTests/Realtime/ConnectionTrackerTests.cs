using FieldEvents.Api.Realtime;
using Shouldly;

namespace FieldEvents.UnitTests.Realtime;

public sealed class ConnectionTrackerTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void IsConnected_NoConnection_ReturnsFalse() =>
        new ConnectionTracker().IsConnected(UserId).ShouldBeFalse();

    [Fact]
    public void IsConnected_TwoTabsOneClosed_StillConnected()
    {
        var tracker = new ConnectionTracker();
        tracker.Connected(UserId);
        tracker.Connected(UserId);

        tracker.Disconnected(UserId);

        tracker.IsConnected(UserId).ShouldBeTrue();
    }

    [Fact]
    public void IsConnected_AllConnectionsClosed_ReturnsFalse()
    {
        var tracker = new ConnectionTracker();
        tracker.Connected(UserId);
        tracker.Connected(UserId);

        tracker.Disconnected(UserId);
        tracker.Disconnected(UserId);

        tracker.IsConnected(UserId).ShouldBeFalse();
    }

    [Fact]
    public void IsConnected_OtherUserConnected_DoesNotAffectThisUser()
    {
        var tracker = new ConnectionTracker();

        tracker.Connected(Guid.NewGuid());

        tracker.IsConnected(UserId).ShouldBeFalse();
    }
}
