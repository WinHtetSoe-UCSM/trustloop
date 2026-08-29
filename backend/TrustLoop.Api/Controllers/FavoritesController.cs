using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/favorites")]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
    {
        _favoriteService = favoriteService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetFavorites(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<ProductListDto>>.Fail("Unauthorized."));
        }

        var result = await _favoriteService.GetFavoritesAsync(userId, page, pageSize);
        return Ok(ApiResponse<PagedResult<ProductListDto>>.Ok(result));
    }

    [HttpPost("{productId:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Add(Guid productId)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var (success, message) = await _favoriteService.AddAsync(userId, productId);
        if (!success)
        {
            return NotFound(ApiResponse<object>.Fail(message));
        }

        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    [HttpDelete("{productId:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Remove(Guid productId)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var (success, message) = await _favoriteService.RemoveAsync(userId, productId);
        if (!success)
        {
            return BadRequest(ApiResponse<object>.Fail(message));
        }

        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    [HttpGet("{productId:guid}/status")]
    public async Task<ActionResult<ApiResponse<object>>> Status(Guid productId)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var isFavorite = await _favoriteService.IsFavoriteAsync(userId, productId);
        return Ok(ApiResponse<object>.Ok(new { isFavorite }));
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
}
