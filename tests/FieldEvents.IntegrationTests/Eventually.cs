namespace FieldEvents.IntegrationTests;

/// <summary>Waits for something the background delivery worker does on its own, with a hard limit so a bug fails fast.</summary>
internal static class Eventually
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(50);

    public static async Task<bool> TrueAsync(Func<Task<bool>> condition, Action? betweenChecks = null)
    {
        var deadline = DateTime.UtcNow + Timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (await condition())
            {
                return true;
            }

            betweenChecks?.Invoke();
            await Task.Delay(CheckInterval);
        }

        return false;
    }
}
