using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface IConversationService
{
    Task<(bool Success, ConversationDto? Data, string Message)> GetOrCreateAsync(Guid productId, string buyerId);
    Task<PagedResult<ConversationDto>> GetMineAsync(string userId, int page = 1, int pageSize = 20);
    Task<ConversationDto?> GetByIdAsync(Guid id, string userId);
    Task<(bool Success, PagedResult<MessageDto>? Data, string Message)> GetMessagesAsync(Guid conversationId, string userId, int page = 1, int pageSize = 50);
    Task<(bool Success, MessageDto? Data, string Message)> SendMessageAsync(Guid conversationId, string senderId, SendMessageDto dto);
    Task<(bool Success, string Message)> MarkReadAsync(Guid conversationId, string userId);
}
