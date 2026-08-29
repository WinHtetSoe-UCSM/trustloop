using System.ComponentModel.DataAnnotations;
using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Models.DTOs;

public class OfferDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string? ProductImage { get; set; }
    public string BuyerId { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? Message { get; set; }
    public OfferStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public Guid? ParentOfferId { get; set; }
}

public class CreateOfferDto
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [StringLength(1000)]
    public string? Message { get; set; }
}

public class CounterOfferDto
{
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [StringLength(1000)]
    public string? Message { get; set; }
}

public class ConversationDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string? ProductImage { get; set; }
    public string BuyerId { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastMessageAt { get; set; }
    public string? LastMessagePreview { get; set; }
    public int UnreadCount { get; set; }
}

public class CreateConversationDto
{
    [Required]
    public Guid ProductId { get; set; }
}

public class MessageDto
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}

public class SendMessageDto
{
    [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string MessageText { get; set; } = string.Empty;
}

public class TransactionDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string? ProductImage { get; set; }
    public Guid OfferId { get; set; }
    public string BuyerId { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public TransactionStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class ReviewDto
{
    public Guid Id { get; set; }
    public string ReviewerId { get; set; } = string.Empty;
    public string ReviewerName { get; set; } = string.Empty;
    public string? ReviewerProfileImage { get; set; }
    public string ReviewedUserId { get; set; } = string.Empty;
    public string ReviewedUserName { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public Guid TransactionId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateReviewDto
{
    [Required]
    public Guid TransactionId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(1000)]
    public string? Comment { get; set; }
}

public class NotificationDto
{
    public Guid Id { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ReferenceId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ReportDto
{
    public Guid Id { get; set; }
    public string ReporterId { get; set; } = string.Empty;
    public Guid? ProductId { get; set; }
    public string? ReportedUserId { get; set; }
    public ReportReason Reason { get; set; }
    public string? Description { get; set; }
    public ReportStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

public class CreateReportDto
{
    public Guid? ProductId { get; set; }
    public string? ReportedUserId { get; set; }

    [Required]
    public ReportReason Reason { get; set; }

    [StringLength(2000)]
    public string? Description { get; set; }
}

public class PublicUserProfileDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ProfileImage { get; set; }
    public string? Bio { get; set; }
    public string? Location { get; set; }
    public DateTime MemberSince { get; set; }
    public bool IsVerified { get; set; }
    public decimal TrustScore { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public int CompletedTransactionCount { get; set; }
    public double ResponseRateEstimate { get; set; }
    public int ListingsCount { get; set; }
    public List<ReviewDto> ReviewsPreview { get; set; } = [];
    public TrustScoreExplanationDto? TrustExplanation { get; set; }
}
