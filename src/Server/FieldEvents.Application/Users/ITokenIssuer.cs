using FieldEvents.Domain.Users;

namespace FieldEvents.Application.Users;

/// <summary>Issues the signed access token for a user who has proved who they are.</summary>
public interface ITokenIssuer
{
    (string Token, DateTimeOffset ExpiresAt) Issue(User user);
}
