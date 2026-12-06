using System.Threading.Channels;

namespace FieldEvents.Agent.Delivery;

/// <summary>
/// Wakes the delivery worker as soon as an event is saved, so delivery starts immediately instead of on the next poll.
/// Signals arriving while the worker is busy collapse into one, which is enough: each cycle sends everything due.
/// </summary>
public sealed class DeliverySignal
{
    private readonly Channel<bool> _channel = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Notify() => _channel.Writer.TryWrite(true);

    public async Task WaitAsync(CancellationToken cancellationToken) => await _channel.Reader.ReadAsync(cancellationToken);
}
