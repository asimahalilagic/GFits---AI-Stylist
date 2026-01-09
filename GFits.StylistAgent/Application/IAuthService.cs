using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Service for user authentication (sign up, sign in, token generation).
/// </summary>
public interface IAuthService
{
    Task<(User user, string token)> SignUpAsync(string email, string password, string? name, CancellationToken cancellationToken = default);
    Task<(User user, string token)> SignInAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default);
}
