using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Hubs;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class ConversationService : IConversationService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;
    private readonly IHubContext<ChatHub> _hub;

    public ConversationService(
        AppDbContext db,
        INotificationService notifications,
        IHubContext<ChatHub> hub)
    {
        _db = db;
        _notifications = notifications;
        _hub = hub;
    }

    public async Task<(bool Success, ConversationDto? Data, string Message)> GetOrCreateAsync(Guid productId, string buyerId)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
        {
            return (false, null, "Product not found.");
        }

        if (product.SellerId == buyerId)
        {
            return (false, null, "You cannot start a conversation with yourself.");
        }

        var existing = await _db.Conversations
            .FirstOrDefaultAsync(c => c.ProductId == productId && c.BuyerId == buyerId && c.SellerId == product.SellerId);

        if (existing is not null)
        {
            return (true, await MapConversationAsync(existing.Id, buyerId), "Conversation ready.");
        }

        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            BuyerId = buyerId,
            SellerId = product.SellerId,
            CreatedAt = DateTime.UtcNow,
            LastMessageAt = DateTime.UtcNow
        };

        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync();

        return (true, await MapConversationAsync(conversation.Id, buyerId), "Conversation created.");
    }

    public async Task<PagedResult<ConversationDto>> GetMineAsync(string userId, int page = 1, int pageSize = 20)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Conversations.AsNoTracking()
            .Where(c => c.BuyerId == userId || c.SellerId == userId);

        var totalItems = await query.CountAsync();
        var ids = await query
            .OrderByDescending(c => c.LastMessageAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => c.Id)
            .ToListAsync();

        var items = new List<ConversationDto>();
        foreach (var id in ids)
        {
            var dto = await MapConversationAsync(id, userId);
            if (dto is not null)
            {
                items.Add(dto);
            }
        }

        return new PagedResult<ConversationDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    public async Task<ConversationDto?> GetByIdAsync(Guid id, string userId)
    {
        var exists = await _db.Conversations.AsNoTracking()
            .AnyAsync(c => c.Id == id && (c.BuyerId == userId || c.SellerId == userId));

        return exists ? await MapConversationAsync(id, userId) : null;
    }

    public async Task<(bool Success, PagedResult<MessageDto>? Data, string Message)> GetMessagesAsync(
        Guid conversationId, string userId, int page = 1, int pageSize = 50)
    {
        var conversation = await _db.Conversations.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == conversationId);

        if (conversation is null)
        {
            return (false, null, "Conversation not found.");
        }

        if (conversation.BuyerId != userId && conversation.SellerId != userId)
        {
            return (false, null, "Not allowed.");
        }

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 50 : pageSize;

        var query = _db.Messages.AsNoTracking().Where(m => m.ConversationId == conversationId);
        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MessageDto
            {
                Id = m.Id,
                ConversationId = m.ConversationId,
                SenderId = m.SenderId,
                SenderName = m.Sender.Name,
                MessageText = m.MessageText,
                CreatedAt = m.CreatedAt,
                IsRead = m.IsRead
            })
            .ToListAsync();

        items.Reverse();

        return (true, new PagedResult<MessageDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        }, "OK");
    }

    public async Task<(bool Success, MessageDto? Data, string Message)> SendMessageAsync(
        Guid conversationId, string senderId, SendMessageDto dto)
    {
        var conversation = await _db.Conversations
            .Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.Id == conversationId);

        if (conversation is null)
        {
            return (false, null, "Conversation not found.");
        }

        if (conversation.BuyerId != senderId && conversation.SellerId != senderId)
        {
            return (false, null, "Not allowed.");
        }

        var text = dto.MessageText?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000)
        {
            return (false, null, "Message text is required (max 2000 characters).");
        }

        var now = DateTime.UtcNow;
        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            SenderId = senderId,
            MessageText = text,
            CreatedAt = now,
            IsRead = false
        };

        _db.Messages.Add(message);
        conversation.LastMessageAt = now;
        await _db.SaveChangesAsync();

        var recipientId = conversation.BuyerId == senderId ? conversation.SellerId : conversation.BuyerId;
        await _notifications.CreateAsync(
            recipientId,
            NotificationType.NewMessage,
            "New message",
            $"New message about {conversation.Product.Title}.",
            conversation.Id.ToString());

        var messageDto = await _db.Messages.AsNoTracking()
            .Where(m => m.Id == message.Id)
            .Select(m => new MessageDto
            {
                Id = m.Id,
                ConversationId = m.ConversationId,
                SenderId = m.SenderId,
                SenderName = m.Sender.Name,
                MessageText = m.MessageText,
                CreatedAt = m.CreatedAt,
                IsRead = m.IsRead
            })
            .FirstAsync();

        await _hub.Clients.Group(conversationId.ToString())
            .SendAsync("ReceiveMessage", messageDto);

        return (true, messageDto, "Message sent.");
    }

    public async Task<(bool Success, string Message)> MarkReadAsync(Guid conversationId, string userId)
    {
        var conversation = await _db.Conversations.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == conversationId);

        if (conversation is null)
        {
            return (false, "Conversation not found.");
        }

        if (conversation.BuyerId != userId && conversation.SellerId != userId)
        {
            return (false, "Not allowed.");
        }

        await _db.Messages
            .Where(m => m.ConversationId == conversationId && m.SenderId != userId && !m.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));

        return (true, "Messages marked as read.");
    }

    private async Task<ConversationDto?> MapConversationAsync(Guid id, string userId)
    {
        var conversation = await _db.Conversations.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.ProductId,
                ProductTitle = c.Product.Title,
                ProductImage = c.Product.Images
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.DisplayOrder)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(),
                c.BuyerId,
                BuyerName = c.Buyer.Name,
                c.SellerId,
                SellerName = c.Seller.Name,
                c.CreatedAt,
                c.LastMessageAt,
                LastMessagePreview = c.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => m.MessageText)
                    .FirstOrDefault(),
                UnreadCount = c.Messages.Count(m => m.SenderId != userId && !m.IsRead)
            })
            .FirstOrDefaultAsync();

        if (conversation is null)
        {
            return null;
        }

        return new ConversationDto
        {
            Id = conversation.Id,
            ProductId = conversation.ProductId,
            ProductTitle = conversation.ProductTitle,
            ProductImage = conversation.ProductImage,
            BuyerId = conversation.BuyerId,
            BuyerName = conversation.BuyerName,
            SellerId = conversation.SellerId,
            SellerName = conversation.SellerName,
            CreatedAt = conversation.CreatedAt,
            LastMessageAt = conversation.LastMessageAt,
            LastMessagePreview = conversation.LastMessagePreview,
            UnreadCount = conversation.UnreadCount
        };
    }
}
