using NeoArchiveAI.Domain.Common;
using NeoArchiveAI.Domain.Enums;

namespace NeoArchiveAI.Domain.Entities;

public class User : BaseEntity
{
    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public bool IsEmailConfirmed { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public EntityStatus Status { get; private set; }

    private User()
    {
    }

    public User(
        string firstName,
        string lastName,
        string email,
        string passwordHash)
        : this(firstName, lastName, email, passwordHash, UserRole.User)
    {
    }

    private User(
        string firstName,
        string lastName,
        string email,
        string passwordHash,
        UserRole role)
    {
        Guard.AgainstNullOrWhiteSpace(firstName, nameof(firstName));
        Guard.AgainstNullOrWhiteSpace(lastName, nameof(lastName));
        Guard.AgainstNullOrWhiteSpace(email, nameof(email));
        Guard.AgainstNullOrWhiteSpace(passwordHash, nameof(passwordHash));

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;

        Status = EntityStatus.Active;
        Role = role;
        IsEmailConfirmed = false;
    }

    public static User CreateAdministrator(
        string firstName,
        string lastName,
        string email,
        string passwordHash) =>
        new(firstName, lastName, email, passwordHash, UserRole.Admin);

    public void UpdateProfile(
        string firstName,
        string lastName,
        string email)
    {
        Guard.AgainstNullOrWhiteSpace(firstName, nameof(firstName));
        Guard.AgainstNullOrWhiteSpace(lastName, nameof(lastName));
        Guard.AgainstNullOrWhiteSpace(email, nameof(email));

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email.Trim().ToLowerInvariant();

        SetUpdated();
    }

    public void ConfirmEmail()
    {
        if (IsEmailConfirmed)
            return;

        IsEmailConfirmed = true;

        SetUpdated();
    }

    public void UpdatePassword(string passwordHash)
    {
        Guard.AgainstNullOrWhiteSpace(passwordHash, nameof(passwordHash));

        PasswordHash = passwordHash;

        SetUpdated();
    }

    public void RegisterLogin()
    {
        LastLoginAt = DateTime.UtcNow;

        SetUpdated();
    }

    public void PromoteToAdmin()
    {
        if (Role == UserRole.Admin)
            return;

        Role = UserRole.Admin;

        SetUpdated();
    }

    public void Delete()
    {
        if (Status == EntityStatus.Deleted)
            return;

        Status = EntityStatus.Deleted;

        SetUpdated();
    }
}
