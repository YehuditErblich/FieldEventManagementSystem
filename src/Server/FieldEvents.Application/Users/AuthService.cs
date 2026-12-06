using FieldEvents.Application.Common;
using FieldEvents.Domain.Users;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Application.Users;

public sealed class AuthService(
    IAppDbContext db,
    IPasswordHasher<User> passwordHasher,
    ITokenIssuer tokenIssuer,
    IValidator<LoginRequest> validator)
{
    /// <summary>Returns a token for valid credentials, or null. Unknown user and wrong password look the same to the caller.</summary>
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await db.Users.SingleOrDefaultAsync(u => u.UserName == request.UserName, cancellationToken);
        if (user is null
            || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        var (token, expiresAt) = tokenIssuer.Issue(user);
        return new LoginResponse(token, expiresAt, user.UserName, user.Role.ToString());
    }

    /// <summary>Creates a user with a hashed password unless the user name is taken. Used to bootstrap the first dispatcher.</summary>
    public async Task EnsureUserAsync(string userName, string password, UserRole role, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(u => u.UserName == userName, cancellationToken))
        {
            return;
        }

        var user = User.Create(userName, role);
        user.SetPasswordHash(passwordHasher.HashPassword(user, password));
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
    }
}
