using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface IAuthService
{
    Task<(bool Success, AuthResponse? Data, string Message, List<string>? Errors)> RegisterAsync(RegisterRequest request);
    Task<(bool Success, AuthResponse? Data, string Message)> LoginAsync(LoginRequest request);
    Task<UserDto?> GetCurrentUserAsync(string userId);
}
