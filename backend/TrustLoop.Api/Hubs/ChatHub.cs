using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IConversationService _conversations;

    public ChatHub(IConversationService conversations)
    {
        _conversations = conversations;
    }

    public async Task JoinConversation(string conversationId)
    {
        var userId = Context.UserIdentifier;
        if (userId is null || !Guid.TryParse(conversationId, out var id))
        {
            throw new HubException("Unauthorized.");
        }

        var conversation = await _conversations.GetByIdAsync(id, userId);
        if (conversation is null)
        {
            throw new HubException("Conversation not found.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, conversationId);
    }

    public async Task LeaveConversation(string conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, conversationId);
    }

    public async Task SendMessage(string conversationId, string messageText)
    {
        var userId = Context.UserIdentifier;
        if (userId is null || !Guid.TryParse(conversationId, out var id))
        {
            throw new HubException("Unauthorized.");
        }

        var (success, data, message) = await _conversations.SendMessageAsync(
            id,
            userId,
            new SendMessageDto { MessageText = messageText });

        if (!success || data is null)
        {
            throw new HubException(message);
        }
    }
}
