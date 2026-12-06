namespace FieldEvents.Domain.Users;

public sealed class User
{
    private User(Guid id, string userName, UserRole role)
    {
        Id = id;
        UserName = userName;
        Role = role;
        PasswordHash = string.Empty;
    }

    public Guid Id { get; private set; }

    public string UserName { get; private set; }

    /// <summary>A one-way hash; the password itself is never stored.</summary>
    public string PasswordHash { get; private set; }

    public UserRole Role { get; private set; }

    public static User Create(string userName, UserRole role) => new(Guid.NewGuid(), userName, role);

    public void SetPasswordHash(string passwordHash) => PasswordHash = passwordHash;
}
