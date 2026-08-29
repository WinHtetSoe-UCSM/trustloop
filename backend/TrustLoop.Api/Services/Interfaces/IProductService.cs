using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductListDto>> GetProductsAsync(ProductQueryParams query, string? currentUserId);
    Task<ProductDetailDto?> GetProductByIdAsync(Guid id, string? currentUserId);
    Task<(bool Success, ProductDetailDto? Data, string Message, List<string>? Errors)> CreateAsync(CreateProductDto dto, string sellerId);
    Task<(bool Success, ProductDetailDto? Data, string Message, List<string>? Errors)> UpdateAsync(Guid id, UpdateProductDto dto, string userId, bool isAdmin);
    Task<(bool Success, string Message)> DeleteAsync(Guid id, string userId, bool isAdmin);
    Task<PagedResult<ProductListDto>> GetMyListingsAsync(string sellerId, int page, int pageSize);
}
