using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// Service for user authentication using JWT tokens and password hashing.
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly GFitsDbContext _dbContext;
    private readonly IConfiguration _configuration;

    public AuthService(GFitsDbContext dbContext, IConfiguration configuration)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public async Task<(User user, string token)> SignUpAsync(string email, string password, string? name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password is required.", nameof(password));
        if (password.Length < 6)
            throw new ArgumentException("Password must be at least 6 characters.", nameof(password));

        var normalizedEmail = email.ToLowerInvariant().Trim();

        // Check if user already exists
        var existingUser = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
        
        if (existingUser != null)
        {
            Console.WriteLine($"[AUTH] Sign up failed: User already exists: {normalizedEmail}");
            throw new InvalidOperationException("User with this email already exists.");
        }

        // Hash password
        var passwordHash = HashPassword(password);
        Console.WriteLine($"[AUTH] Sign up - Password hash created: {passwordHash.Substring(0, Math.Min(20, passwordHash.Length))}...");

        // Create user
        var userId = Guid.NewGuid();
        var user = new User(
            userId,
            normalizedEmail,
            passwordHash,
            name);

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        Console.WriteLine($"[AUTH] Sign up successful - User created: {normalizedEmail}, ID: {userId}");

        // Generate token
        var token = GenerateJwtToken(user);

        return (user, token);
    }

    public async Task<(User user, string token)> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password is required.", nameof(password));

        var normalizedEmail = email.ToLowerInvariant().Trim();
        
        // Find user
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user == null)
        {
            Console.WriteLine($"[AUTH] Sign in failed: User not found for email: {normalizedEmail}");
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        Console.WriteLine($"[AUTH] User found: {user.Email}, ID: {user.Id}");

        // Verify password
        var passwordMatches = VerifyPassword(password, user.PasswordHash);

        if (!passwordMatches)
        {
            Console.WriteLine($"[AUTH] Sign in failed: Password mismatch for user: {user.Email}");
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        // Update last login - need to explicitly mark as modified for EF Core
        try
        {
            user.UpdateLastLogin();
            _dbContext.Entry(user).Property(u => u.LastLoginAt).IsModified = true;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // Log but don't fail sign-in if last login update fails
            Console.WriteLine($"[AUTH] Warning: Failed to update last login: {ex.Message}");
            // Continue with token generation
        }

        Console.WriteLine($"[AUTH] Sign in successful for user: {user.Email}");

        // Generate token
        var token = GenerateJwtToken(user);

        return (user, token);
    }

    public async Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        return await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant().Trim(), cancellationToken);
    }

    private string HashPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password cannot be null or empty.", nameof(password));

        using var sha256 = SHA256.Create();
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var hashedBytes = sha256.ComputeHash(passwordBytes);
        var hashString = Convert.ToBase64String(hashedBytes);
        
        Console.WriteLine($"[AUTH] HashPassword - Input length: {password.Length}, Hash: {hashString.Substring(0, Math.Min(20, hashString.Length))}...");
        
        return hashString;
    }

    private bool VerifyPassword(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(passwordHash))
        {
            Console.WriteLine($"[AUTH] VerifyPassword - Empty password or hash");
            return false;
        }

        var hashOfInput = HashPassword(password);
        var matches = hashOfInput == passwordHash;
        
        Console.WriteLine($"[AUTH] VerifyPassword - Input hash: {hashOfInput.Substring(0, Math.Min(20, hashOfInput.Length))}..., Stored: {passwordHash.Substring(0, Math.Min(20, passwordHash.Length))}..., Match: {matches}");
        
        return matches;
    }

    private string GenerateJwtToken(User user)
    {
        var key = _configuration["Jwt:Key"] ?? "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLongForHS256";
        var issuer = _configuration["Jwt:Issuer"] ?? "GFits";
        var audience = _configuration["Jwt:Audience"] ?? "GFitsUsers";
        var expiryMinutes = int.Parse(_configuration["Jwt:ExpiryMinutes"] ?? "1440"); // 24 hours default

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name ?? user.Email)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
