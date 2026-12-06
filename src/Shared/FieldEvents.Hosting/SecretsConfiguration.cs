using Microsoft.Extensions.Configuration;

namespace FieldEvents.Hosting;

public static class SecretsConfiguration
{
    public const string PathVariable = "FIELDEVENTS_SECRETS_PATH";

    /// <summary>Loads the private secrets file kept outside the repository, when its path is set.</summary>
    public static IConfigurationBuilder AddSecretsFile(this IConfigurationBuilder configuration)
    {
        var secretsPath = Environment.GetEnvironmentVariable(PathVariable);
        return string.IsNullOrWhiteSpace(secretsPath)
            ? configuration
            : configuration.AddJsonFile(secretsPath, optional: false, reloadOnChange: false);
    }
}
