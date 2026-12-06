namespace FieldEvents.Agent.Delivery;

/// <summary>How long to wait before the next delivery attempt: doubles after each failure, up to a cap.</summary>
public static class RetryPolicy
{
    public static readonly TimeSpan BaseDelay = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan MaxDelay = TimeSpan.FromMinutes(10);

    // Beyond this exponent the delay is above the cap anyway; stopping here avoids overflow.
    private const int MaxExponent = 20;

    public static TimeSpan NextDelay(int attemptCount)
    {
        var exponent = Math.Clamp(attemptCount - 1, 0, MaxExponent);
        var delay = BaseDelay * Math.Pow(2, exponent);
        return delay < MaxDelay ? delay : MaxDelay;
    }
}
