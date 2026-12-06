using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FieldEvents.Api.Authentication;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The signed-in user's id, from the token's <c>sub</c> claim.</summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
}
