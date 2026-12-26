using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NeoArchiveAI.Domain.Entities;
using NeoArchiveAI.Domain.Enums;

namespace NeoArchiveAI.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.LastName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Email)
            .HasMaxLength(200)
            .IsRequired();

        builder.HasIndex(x => x.Email)
            .IsUnique();

        builder.HasIndex(x => x.Role)
            .IsUnique()
            .HasDatabaseName("UX_Users_OneActiveAdmin")
            .HasFilter("\"Role\" = 'ADMIN' AND \"Status\" = 1");

        builder.Property(x => x.PasswordHash)
            .IsRequired();

        builder.Property(x => x.Role)
            .HasMaxLength(5)
            .HasConversion(
                role => ConvertRoleToDatabase(role),
                value => ConvertRoleFromDatabase(value))
            .IsRequired();

        builder.Property(x => x.IsEmailConfirmed)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.LastLoginAt);
    }

    private static string ConvertRoleToDatabase(UserRole role)
    {
        return role switch
        {
            UserRole.User => "USER",
            UserRole.Admin => "ADMIN",
            _ => throw new InvalidOperationException(
                $"The user role '{role}' is not supported.")
        };
    }

    private static UserRole ConvertRoleFromDatabase(string value)
    {
        return value switch
        {
            "USER" => UserRole.User,
            "ADMIN" => UserRole.Admin,
            _ => throw new InvalidOperationException(
                $"The stored user role '{value}' is not supported.")
        };
    }
}
