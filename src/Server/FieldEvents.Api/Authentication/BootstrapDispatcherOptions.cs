namespace FieldEvents.Api.Authentication;

/// <summary>
/// The first dispatcher account, from the secrets file. User management is outside the implemented flow, so this is
/// how the system gets a user who can log in. Leaving the section empty creates nobody.
/// </summary>
public sealed class BootstrapDispatcherOptions
{
    public const string SectionName = "BootstrapDispatcher";

    public string UserName { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;
}
