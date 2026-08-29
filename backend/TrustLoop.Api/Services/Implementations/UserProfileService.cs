using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class UserProfileService : IUserProfileService
{
    private readonly AppDbContext _db;
    private readonly ITrustScoreService _trustScore;

    public UserProfileService(AppDbContext db, ITrustScoreService trustScore)
    {
        _db = db;
        _trustScore = trustScore;
    }

    public async Task<PublicUserProfileDto?> GetPublicProfileAsync(string userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null || user.IsSuspended)
        {
            return null;
        }

        var reviews = await _db.Reviews.AsNoTracking()
            .Where(r => r.ReviewedUserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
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

        var reviewCount = await _db.Reviews.CountAsync(r => r.ReviewedUserId == userId);
        var averageRating = reviewCount == 0
            ? 0
            : await _db.Reviews.Where(r => r.ReviewedUserId == userId).AverageAsync(r => (double)r.Rating);

        var completedTx = await _db.Transactions.CountAsync(t =>
            (t.BuyerId == userId || t.SellerId == userId) &&
            t.Status == TransactionStatus.Completed);

        var receivedOffers = await _db.Offers.CountAsync(o => o.SellerId == userId);
        var respondedOffers = await _db.Offers.CountAsync(o =>
            o.SellerId == userId &&
            o.Status != OfferStatus.Pending &&
            o.Status != OfferStatus.Expired);

        var responseRate = receivedOffers == 0 ? 0 : Math.Round(respondedOffers / (double)receivedOffers * 100, 1);

        var listingsCount = await _db.Products.CountAsync(p =>
            p.SellerId == userId &&
            (p.Status == ProductStatus.Active || p.Status == ProductStatus.Reserved || p.Status == ProductStatus.Sold));

        var explanation = await _trustScore.GetExplanationAsync(userId);

        return new PublicUserProfileDto
        {
            Id = user.Id,
            Name = user.Name,
            ProfileImage = user.ProfileImage,
            Bio = user.Bio,
            Location = user.Location,
            MemberSince = user.CreatedAt,
            IsVerified = user.IsVerified,
            TrustScore = explanation?.Score ?? user.TrustScore,
            AverageRating = Math.Round(averageRating, 2),
            ReviewCount = reviewCount,
            CompletedTransactionCount = completedTx,
            ResponseRateEstimate = responseRate,
            ListingsCount = listingsCount,
            ReviewsPreview = reviews,
            TrustExplanation = explanation
        };
    }
}
