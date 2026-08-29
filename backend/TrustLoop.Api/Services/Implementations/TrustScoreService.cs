using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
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
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return;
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
        var raw =
            completedScore * 0.30 +
            ratingsScore * 0.30 +
            responseScore * 0.15 +
            accountAgeScore * 0.15 +
            verificationScore * 0.10;

        if (!hasHistory)
        {
            raw = Math.Min(raw, 40.0);
        }

        user.TrustScore = Math.Round((decimal)Math.Clamp(raw, 0, 100), 2);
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
}
