namespace FieldEvents.Api.Authentication;

public static class RateLimits
{
    /// <summary>Limits login attempts per client address, to slow down password guessing.</summary>
    public const string Login = "login";

    public const int LoginPermitsPerMinute = 10;
}
