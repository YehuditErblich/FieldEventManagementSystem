namespace FieldEvents.Application.Users;

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, string UserName, string Role);
