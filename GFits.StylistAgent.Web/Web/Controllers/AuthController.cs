using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
    }

    [HttpPost("signup")]
    public async Task<ActionResult<AuthResponse>> SignUp([FromBody] SignUpRequest request, CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest(new { message = "Request is required." });
        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required." });
        if (string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Password is required." });

        try
        {
            var (user, token) = await _authService.SignUpAsync(
                request.Email,
                request.Password,
                request.Name,
                cancellationToken);

            return Ok(new AuthResponse
            {
                UserId = user.Id,
                Email = user.Email,
                Name = user.Name,
                Token = token
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Error during sign up: {ex.Message}" });
        }
    }

    [HttpPost("signin")]
    public async Task<ActionResult<AuthResponse>> SignIn([FromBody] SignInRequest request, CancellationToken cancellationToken)
    {
        if (request == null)
            return BadRequest(new { message = "Request is required." });
        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required." });
        if (string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Password is required." });

        try
        {
            Console.WriteLine($"[AUTH CONTROLLER] Sign in attempt for email: {request.Email}");
            var (user, token) = await _authService.SignInAsync(
                request.Email,
                request.Password,
                cancellationToken);

            Console.WriteLine($"[AUTH CONTROLLER] Sign in successful for user: {user.Email}, Token generated: {!string.IsNullOrEmpty(token)}");

            return Ok(new AuthResponse
            {
                UserId = user.Id,
                Email = user.Email,
                Name = user.Name,
                Token = token
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"[AUTH CONTROLLER] Sign in failed: {ex.Message}");
            return Unauthorized(new { message = "Invalid email or password." });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AUTH CONTROLLER] Sign in error: {ex.Message}");
            Console.WriteLine($"[AUTH CONTROLLER] Stack trace: {ex.StackTrace}");
            return StatusCode(500, new { message = $"Error during sign in: {ex.Message}" });
        }
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserInfoResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var user = await _authService.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(new UserInfoResponse
        {
            UserId = user.Id,
            Email = user.Email,
            Name = user.Name,
            CreatedAt = user.CreatedAt
        });
    }
}

public record SignUpRequest(string Email, string Password, string? Name);
public record SignInRequest(string Email, string Password);

public sealed class AuthResponse
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string Token { get; set; } = string.Empty;
}

public sealed class UserInfoResponse
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
