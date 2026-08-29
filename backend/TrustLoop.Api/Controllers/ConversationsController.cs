using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/conversations")]
public class ConversationsController : ControllerBase
{
    private readonly IConversationService _conversations;

    public ConversationsController(IConversationService conversations)
    {
        _conversations = conversations;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ConversationDto>>> GetOrCreate([FromBody] CreateConversationDto dto)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<ConversationDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _conversations.GetOrCreateAsync(dto.ProductId, userId);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<ConversationDto>.Fail(message));
        }

        return Ok(ApiResponse<ConversationDto>.Ok(data, message));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ConversationDto>>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<ConversationDto>>.Fail("Unauthorized."));
        }

        var result = await _conversations.GetMineAsync(userId, page, pageSize);
        return Ok(ApiResponse<PagedResult<ConversationDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<ConversationDto>>> GetById(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<ConversationDto>.Fail("Unauthorized."));
        }

        var conversation = await _conversations.GetByIdAsync(id, userId);
        if (conversation is null)
        {
            return NotFound(ApiResponse<ConversationDto>.Fail("Conversation not found."));
        }

        return Ok(ApiResponse<ConversationDto>.Ok(conversation));
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<ApiResponse<PagedResult<MessageDto>>>> GetMessages(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<MessageDto>>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _conversations.GetMessagesAsync(id, userId, page, pageSize);
        if (!success || data is null)
        {
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(ApiResponse<PagedResult<MessageDto>>.Fail(message));
            }

            return Forbid();
        }

        return Ok(ApiResponse<PagedResult<MessageDto>>.Ok(data));
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<ApiResponse<MessageDto>>> SendMessage(Guid id, [FromBody] SendMessageDto dto)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<MessageDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _conversations.SendMessageAsync(id, userId, dto);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<MessageDto>.Fail(message));
        }

        return Ok(ApiResponse<MessageDto>.Ok(data, message));
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<ApiResponse<object>>> MarkRead(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var (success, message) = await _conversations.MarkReadAsync(id, userId);
        if (!success)
        {
            return BadRequest(ApiResponse<object>.Fail(message));
        }

        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
}
