using System;

namespace GFits.StylistAgent.Domain;

/// <summary>
/// Represents a user account with authentication credentials.
/// </summary>
public sealed class User
{
    public Guid Id { get; }
    public string Email { get; }
    public string PasswordHash { get; } // Hashed password
    public string? Name { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? LastLoginAt { get; private set; }

    #pragma warning disable CS8618
    private User() { } // For EF Core
    #pragma warning restore CS8618

    public User(
        Guid id,
        string email,
        string passwordHash,
        string? name = null,
        DateTimeOffset? createdAt = null)
    {
        Id = id != Guid.Empty ? id : throw new ArgumentException("User Id must not be empty.", nameof(id));
        Email = !string.IsNullOrWhiteSpace(email) 
            ? email.ToLowerInvariant().Trim() 
            : throw new ArgumentException("Email is required.", nameof(email));
        PasswordHash = !string.IsNullOrWhiteSpace(passwordHash) 
            ? passwordHash 
            : throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        Name = name;
        CreatedAt = createdAt ?? DateTimeOffset.UtcNow;
    }

    public void UpdateLastLogin()
    {
        LastLoginAt = DateTimeOffset.UtcNow;
    }
}
