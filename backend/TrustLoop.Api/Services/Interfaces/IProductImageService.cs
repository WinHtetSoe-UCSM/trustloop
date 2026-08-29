using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface IProductImageService
{
    Task<(bool Success, ProductImageDto? Data, string Message)> UploadAsync(Guid productId, IFormFile file, string userId, bool isAdmin);
    Task<(bool Success, string Message)> DeleteAsync(Guid productId, Guid imageId, string userId, bool isAdmin);
    Task<(bool Success, string Message)> SetPrimaryAsync(Guid productId, Guid imageId, string userId, bool isAdmin);
}
