using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface IFavoriteService
{
    Task<(bool Success, string Message)> AddAsync(string userId, Guid productId);
    Task<(bool Success, string Message)> RemoveAsync(string userId, Guid productId);
    Task<PagedResult<ProductListDto>> GetFavoritesAsync(string userId, int page, int pageSize);
    Task<bool> IsFavoriteAsync(string userId, Guid productId);
}
