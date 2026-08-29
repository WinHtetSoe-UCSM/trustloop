using System.Data;
using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class TrustScoreService : ITrustScoreService
{
    private readonly AppDbContext _db;

    public TrustScoreService(AppDbContext db)
    {
        _db = db;
    }

    public async Task CalculateAndUpdateAsync(string userId)
    {
        var explanation = await BuildExplanationAsync(userId);
        if (explanation is null)
        {
            return;
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return;
        }

        user.TrustScore = explanation.Score;
        await _db.SaveChangesAsync();
    }

    public async Task<decimal> GetScoreAsync(string userId)
    {
        var score = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => (decimal?)u.TrustScore)
            .FirstOrDefaultAsync();

        return score ?? 0;
    }

    public Task<TrustScoreExplanationDto?> GetExplanationAsync(string userId)
        => BuildExplanationAsync(userId);

    private async Task<TrustScoreExplanationDto?> BuildExplanationAsync(string userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return null;
        }

        var completedTxCount = await _db.Transactions.CountAsync(t =>
            (t.BuyerId == userId || t.SellerId == userId) &&
            t.Status == TransactionStatus.Completed);

        var ratings = await _db.Reviews
            .Where(r => r.ReviewedUserId == userId)
            .Select(r => r.Rating)
            .ToListAsync();

        var receivedOffers = await _db.Offers.CountAsync(o => o.SellerId == userId);
        var respondedOffers = await _db.Offers.CountAsync(o =>
            o.SellerId == userId &&
            o.Status != OfferStatus.Pending &&
            o.Status != OfferStatus.Expired);

        var completedScore = Math.Min(completedTxCount / 10.0, 1.0) * 100.0;
        var ratingsScore = ratings.Count == 0 ? 0.0 : (ratings.Average() / 5.0) * 100.0;
        var responseScore = receivedOffers == 0 ? 50.0 : (respondedOffers / (double)receivedOffers) * 100.0;
        var ageDays = Math.Max(0, (DateTime.UtcNow - user.CreatedAt).TotalDays);
        var accountAgeScore = Math.Min(ageDays / 365.0, 1.0) * 100.0;
        var verificationScore = user.IsVerified ? 100.0 : 0.0;

        var hasHistory = completedTxCount > 0 || ratings.Count > 0;
        var isNewSeller = !hasHistory;

        var raw =
            completedScore * 0.30 +
            ratingsScore * 0.30 +
            responseScore * 0.15 +
            accountAgeScore * 0.15 +
            verificationScore * 0.10;

        if (isNewSeller)
        {
            raw = Math.Min(raw, 40.0);
        }

        var score = Math.Round((decimal)Math.Clamp(raw, 0, 100), 2);

        var factors = new List<TrustScoreFactorDto>
        {
            new()
            {
                Key = "transactions",
                Label = "Completed transactions",
                Score = Math.Round(completedScore, 1),
                Weight = 0.30,
                Detail = completedTxCount == 0
                    ? "Limited transaction history"
                    : $"{completedTxCount} completed transaction(s)",
                Positive = completedTxCount > 0
            },
            new()
            {
                Key = "rating",
                Label = "Average rating",
                Score = Math.Round(ratingsScore, 1),
                Weight = 0.30,
                Detail = ratings.Count == 0
                    ? "No reviews yet"
                    : $"{ratings.Average():0.0}/5 from {ratings.Count} review(s)",
                Positive = ratings.Count > 0 && ratings.Average() >= 4
            },
            new()
            {
                Key = "response",
                Label = "Offer response activity",
                Score = Math.Round(responseScore, 1),
                Weight = 0.15,
                Detail = receivedOffers == 0
                    ? "Not enough offer activity yet"
                    : $"Responded to {respondedOffers}/{receivedOffers} offers",
                Positive = receivedOffers > 0 && responseScore >= 70
            },
            new()
            {
                Key = "accountAge",
                Label = "Account activity",
                Score = Math.Round(accountAgeScore, 1),
                Weight = 0.15,
                Detail = $"Member for {Math.Floor(ageDays)} day(s)",
                Positive = ageDays >= 30
            },
            new()
            {
                Key = "verified",
                Label = "Verified status",
                Score = Math.Round(verificationScore, 1),
                Weight = 0.10,
                Detail = user.IsVerified ? "Verified account" : "Not verified",
                Positive = user.IsVerified
            }
        };

        var summary = isNewSeller
            ? "New seller — limited transaction history. Score is capped until they complete trades and receive reviews."
            : "Based on completed trades, ratings, offer responsiveness, account age, and verification.";

        return new TrustScoreExplanationDto
        {
            Score = score,
            Summary = summary,
            IsNewSeller = isNewSeller,
            Factors = factors
        };
    }
}
