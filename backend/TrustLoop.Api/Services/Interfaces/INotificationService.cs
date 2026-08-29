using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Services.Interfaces;

public interface INotificationService
{
    Task CreateAsync(string userId, NotificationType type, string title, string message, string? referenceId = null);
    Task<PagedResult<NotificationDto>> GetForUserAsync(string userId, int page = 1, int pageSize = 20, bool unreadOnly = false);
    Task<(bool Success, string Message)> MarkReadAsync(Guid notificationId, string userId);
    Task<(bool Success, string Message)> MarkAllReadAsync(string userId);
}
