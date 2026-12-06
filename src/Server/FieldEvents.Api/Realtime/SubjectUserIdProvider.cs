using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FieldEvents.Api.Realtime;

/// <summary>
/// Tells SignalR which claim identifies a user, so <c>Clients.User(userId)</c> and the connection tracker use the same id
/// as the rest of the system (the token's <c>sub</c> claim, not the default NameIdentifier).
/// </summary>
public sealed class SubjectUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
}
