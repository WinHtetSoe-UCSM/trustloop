using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            return BadRequest(ApiResponse<AuthResponse>.Fail("Validation failed.", errors));
        }

        var (success, data, message, errorsList) = await _authService.RegisterAsync(request);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<AuthResponse>.Fail(message, errorsList));
        }

        return Ok(ApiResponse<AuthResponse>.Ok(data, message));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            return BadRequest(ApiResponse<AuthResponse>.Fail("Validation failed.", errors));
        }

        var (success, data, message) = await _authService.LoginAsync(request);
        if (!success || data is null)
        {
            return Unauthorized(ApiResponse<AuthResponse>.Fail(message));
        }

        return Ok(ApiResponse<AuthResponse>.Ok(data, message));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserDto>>> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<UserDto>.Fail("Unauthorized."));
        }

        var user = await _authService.GetCurrentUserAsync(userId);
        if (user is null)
        {
            return NotFound(ApiResponse<UserDto>.Fail("User not found."));
        }

        return Ok(ApiResponse<UserDto>.Ok(user));
    }
}
