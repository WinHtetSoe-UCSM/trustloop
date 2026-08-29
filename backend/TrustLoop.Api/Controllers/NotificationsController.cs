using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<NotificationDto>>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool unreadOnly = false)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<NotificationDto>>.Fail("Unauthorized."));
        }

        var result = await _notifications.GetForUserAsync(userId, page, pageSize, unreadOnly);
        return Ok(ApiResponse<PagedResult<NotificationDto>>.Ok(result));
    }

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<ApiResponse<object>>> MarkRead(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var (success, message) = await _notifications.MarkReadAsync(id, userId);
        if (!success)
        {
            return NotFound(ApiResponse<object>.Fail(message));
        }

        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<ApiResponse<object>>> MarkAllRead()
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var (success, message) = await _notifications.MarkAllReadAsync(userId);
        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
}
