using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class ReviewService : IReviewService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;
    private readonly ITrustScoreService _trustScore;

    public ReviewService(
        AppDbContext db,
        INotificationService notifications,
        ITrustScoreService trustScore)
    {
        _db = db;
        _notifications = notifications;
        _trustScore = trustScore;
    }

    public async Task<(bool Success, ReviewDto? Data, string Message)> CreateAsync(CreateReviewDto dto, string reviewerId)
    {
        var transaction = await _db.Transactions
            .Include(t => t.Product)
            .FirstOrDefaultAsync(t => t.Id == dto.TransactionId);

        if (transaction is null)
        {
            return (false, null, "Transaction not found.");
        }

        if (transaction.Status != TransactionStatus.Completed)
        {
            return (false, null, "You can only review completed transactions.");
        }

        if (transaction.BuyerId != reviewerId && transaction.SellerId != reviewerId)
        {
            return (false, null, "Not allowed.");
        }

        if (dto.Rating is < 1 or > 5)
        {
            return (false, null, "Rating must be between 1 and 5.");
        }

        var exists = await _db.Reviews.AnyAsync(r =>
            r.TransactionId == dto.TransactionId && r.ReviewerId == reviewerId);

        if (exists)
        {
            return (false, null, "You have already reviewed this transaction.");
        }

        var reviewedUserId = transaction.BuyerId == reviewerId
            ? transaction.SellerId
            : transaction.BuyerId;

        var review = new Review
        {
            Id = Guid.NewGuid(),
            ReviewerId = reviewerId,
            ReviewedUserId = reviewedUserId,
            ProductId = transaction.ProductId,
            TransactionId = transaction.Id,
            Rating = dto.Rating,
            Comment = dto.Comment,
            CreatedAt = DateTime.UtcNow
        };

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();

        await _notifications.CreateAsync(
            reviewedUserId,
            NotificationType.NewReview,
            "New review received",
            $"You received a {dto.Rating}-star review.",
            review.Id.ToString());

        await _trustScore.CalculateAndUpdateAsync(reviewedUserId);

        return (true, await MapAsync(review.Id), "Review created.");
    }

    public async Task<PagedResult<ReviewDto>> GetForUserAsync(string userId, int page = 1, int pageSize = 20)
    {
        return await QueryAsync(r => r.ReviewedUserId == userId, page, pageSize);
    }

    public async Task<PagedResult<ReviewDto>> GetForProductAsync(Guid productId, int page = 1, int pageSize = 20)
    {
        return await QueryAsync(r => r.ProductId == productId, page, pageSize);
    }

    private async Task<PagedResult<ReviewDto>> QueryAsync(
        System.Linq.Expressions.Expression<Func<Review, bool>> predicate,
        int page,
        int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Reviews.AsNoTracking().Where(predicate);
        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                ReviewerId = r.ReviewerId,
                ReviewerName = r.Reviewer.Name,
                ReviewerProfileImage = r.Reviewer.ProfileImage,
                ReviewedUserId = r.ReviewedUserId,
                ReviewedUserName = r.ReviewedUser.Name,
                ProductId = r.ProductId,
                ProductTitle = r.Product.Title,
                TransactionId = r.TransactionId,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<ReviewDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    private async Task<ReviewDto?> MapAsync(Guid id)
    {
        return await _db.Reviews.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                ReviewerId = r.ReviewerId,
                ReviewerName = r.Reviewer.Name,
                ReviewerProfileImage = r.Reviewer.ProfileImage,
                ReviewedUserId = r.ReviewedUserId,
                ReviewedUserName = r.ReviewedUser.Name,
                ProductId = r.ProductId,
                ProductTitle = r.Product.Title,
                TransactionId = r.TransactionId,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .FirstOrDefaultAsync();
    }
}
