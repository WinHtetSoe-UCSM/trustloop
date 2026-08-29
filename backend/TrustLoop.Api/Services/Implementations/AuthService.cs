using Microsoft.AspNetCore.Identity;
using TrustLoop.Api.Constants;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtTokenService jwtTokenService,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    public async Task<(bool Success, AuthResponse? Data, string Message, List<string>? Errors)> RegisterAsync(RegisterRequest request)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
        {
            return (false, null, "An account with this email already exists.", ["Email already registered."]);
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            Name = request.Name.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsVerified = false,
            TrustScore = 0
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            _logger.LogWarning("Registration failed for {Email}: {Errors}", request.Email, string.Join("; ", errors));
            return (false, null, "Registration failed.", errors);
        }

        if (!await _userManager.IsInRoleAsync(user, RoleNames.User))
        {
            await _userManager.AddToRoleAsync(user, RoleNames.User);
        }

        return (true, await BuildAuthResponseAsync(user), "Registration successful.", null);
    }

    public async Task<(bool Success, AuthResponse? Data, string Message)> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            _logger.LogWarning("Authentication failed: unknown email");
            return (false, null, "Invalid email or password.");
        }

        if (user.IsSuspended)
        {
            _logger.LogWarning("Suspended user attempted login {UserId}", user.Id);
            return (false, null, "This account has been suspended. Contact TrustLoop support if you believe this is a mistake.");
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            _logger.LogWarning("Authentication failed for user {UserId}", user.Id);
            return (false, null, "Invalid email or password.");
        }

        return (true, await BuildAuthResponseAsync(user), "Login successful.");
    }

    public async Task<UserDto?> GetCurrentUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return MapUser(user, roles);
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAt) = _jwtTokenService.CreateToken(user, roles);
        _logger.LogInformation("Auth token issued for {UserId}", user.Id);

        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = MapUser(user, roles)
        };
    }

    private static UserDto MapUser(ApplicationUser user, IList<string> roles) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email ?? string.Empty,
        ProfileImage = user.ProfileImage,
        Bio = user.Bio,
        Location = user.Location,
        CreatedAt = user.CreatedAt,
        IsVerified = user.IsVerified,
        TrustScore = user.TrustScore,
        IsSuspended = user.IsSuspended,
        Roles = roles.ToList()
    };
}
