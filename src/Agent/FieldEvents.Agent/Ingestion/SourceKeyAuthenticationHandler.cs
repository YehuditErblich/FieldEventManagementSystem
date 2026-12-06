using System.Security.Claims;
using System.Text.Encodings.Web;
using FieldEvents.Agent.Sources;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace FieldEvents.Agent.Ingestion;

/// <summary>Authenticates an external source by the key it sends in <see cref="ApiKeyHeader"/>; the source id becomes the user name.</summary>
public sealed class SourceKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> schemeOptions,
    ILoggerFactory logger,
    UrlEncoder encoder,
    SourceRegistry sources)
    : AuthenticationHandler<AuthenticationSchemeOptions>(schemeOptions, logger, encoder)
{
    public const string SchemeName = "SourceKey";
    public const string ApiKeyHeader = "X-Api-Key";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyHeader, out var providedKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (sources.FindSourceByKey(providedKey.ToString()) is not { } sourceId)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid source key."));
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, sourceId)], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
