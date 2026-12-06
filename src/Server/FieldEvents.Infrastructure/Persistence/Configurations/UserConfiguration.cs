using FieldEvents.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FieldEvents.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    private const int UserNameMaxLength = 100;
    private const int PasswordHashMaxLength = 200;
    private const int RoleMaxLength = 20;

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.Id).ValueGeneratedNever();
        builder.Property(u => u.UserName).HasMaxLength(UserNameMaxLength);
        builder.Property(u => u.PasswordHash).HasMaxLength(PasswordHashMaxLength);
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(RoleMaxLength);

        builder.HasIndex(u => u.UserName).IsUnique();
    }
}
