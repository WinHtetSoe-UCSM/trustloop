using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface IOfferService
{
    Task<(bool Success, OfferDto? Data, string Message)> CreateAsync(CreateOfferDto dto, string buyerId);
    Task<PagedResult<OfferDto>> GetMyAsync(string buyerId, int page = 1, int pageSize = 20);
    Task<PagedResult<OfferDto>> GetReceivedAsync(string sellerId, int page = 1, int pageSize = 20);
    Task<OfferDto?> GetByIdAsync(Guid id, string userId);
    Task<(bool Success, OfferDto? Data, string Message)> AcceptAsync(Guid id, string sellerId);
    Task<(bool Success, OfferDto? Data, string Message)> RejectAsync(Guid id, string sellerId);
    Task<(bool Success, OfferDto? Data, string Message)> CounterAsync(Guid id, CounterOfferDto dto, string sellerId);
    Task<(bool Success, OfferDto? Data, string Message)> CancelAsync(Guid id, string buyerId);
    Task<(bool Success, List<OfferDto>? Data, string Message)> GetHistoryForProductAsync(Guid productId, string userId);
}
