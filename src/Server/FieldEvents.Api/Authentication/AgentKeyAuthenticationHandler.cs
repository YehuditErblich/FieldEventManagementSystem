using System.Security.Claims;
using System.Text.Encodings.Web;
using FieldEvents.Contracts.Events;
using FieldEvents.Hosting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace FieldEvents.Api.Authentication;

/// <summary>Authenticates the Agent by the dedicated key it sends in <see cref="IngestionApi.ApiKeyHeader"/>.</summary>
public sealed class AgentKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> schemeOptions,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<AgentAuthOptions> agentAuthOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(schemeOptions, logger, encoder)
{
    public const string SchemeName = "AgentKey";

    private readonly byte[] _expectedKeyHash = ApiKeys.Hash(agentAuthOptions.Value.ApiKey);

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(IngestionApi.ApiKeyHeader, out var providedKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!ApiKeys.Matches(providedKey.ToString(), _expectedKeyHash))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid agent key."));
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "agent")], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
