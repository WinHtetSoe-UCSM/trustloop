using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface ITransactionService
{
    Task<PagedResult<TransactionDto>> GetMineAsync(string userId, int page = 1, int pageSize = 20);
    Task<TransactionDto?> GetByIdAsync(Guid id, string userId);
    Task<(bool Success, TransactionDto? Data, string Message)> ConfirmAsync(Guid id, string userId);
    Task<(bool Success, TransactionDto? Data, string Message)> CompleteAsync(Guid id, string userId);
    Task<(bool Success, TransactionDto? Data, string Message)> CancelAsync(Guid id, string userId);
}
