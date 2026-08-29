using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface IReviewService
{
    Task<(bool Success, ReviewDto? Data, string Message)> CreateAsync(CreateReviewDto dto, string reviewerId);
    Task<PagedResult<ReviewDto>> GetForUserAsync(string userId, int page = 1, int pageSize = 20);
    Task<PagedResult<ReviewDto>> GetForProductAsync(Guid productId, int page = 1, int pageSize = 20);
}
