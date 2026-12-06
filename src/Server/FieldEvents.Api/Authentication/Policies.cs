using FieldEvents.Domain.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace FieldEvents.Api.Authentication;

/// <summary>Authorization policies, so role checks are named once instead of repeated as strings.</summary>
public static class Policies
{
    public const string Dispatcher = nameof(UserRole.Dispatcher);
    public const string Technician = nameof(UserRole.Technician);

    /// <summary>User endpoints authenticate with JWT only; the Agent key is accepted solely on the ingestion endpoint.</summary>
    public const string UserScheme = JwtBearerDefaults.AuthenticationScheme;
}
