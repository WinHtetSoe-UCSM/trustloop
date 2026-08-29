using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class RecommendationService : IRecommendationService
{
    private readonly AppDbContext _db;

    public RecommendationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<AiRecommendationResponse> GetRecommendationsAsync(
        string? userId,
        IEnumerable<Guid>? preferredCategoryIds,
        CancellationToken ct = default)
    {
        var preferred = preferredCategoryIds?.Where(id => id != Guid.Empty).Distinct().ToList() ?? [];
        var favoriteCategoryIds = new HashSet<Guid>();
        var favoriteProductIds = new HashSet<Guid>();
        var purchasedCategoryIds = new HashSet<Guid>();
        decimal? avgFavoritePrice = null;
        string? userLocation = null;

        if (!string.IsNullOrEmpty(userId))
        {
            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
            userLocation = user?.Location;

            var favorites = await _db.Favorites.AsNoTracking()
                .Where(f => f.UserId == userId)
                .Include(f => f.Product)
                .OrderByDescending(f => f.CreatedAt)
                .Take(30)
                .ToListAsync(ct);

            favoriteProductIds = favorites.Select(f => f.ProductId).ToHashSet();
            favoriteCategoryIds = favorites.Select(f => f.Product.CategoryId).ToHashSet();
            if (favorites.Count > 0)
            {
                avgFavoritePrice = favorites.Average(f => f.Product.Price);
            }

            var purchases = await _db.Transactions.AsNoTracking()
                .Where(t => t.BuyerId == userId)
                .Include(t => t.Product)
                .OrderByDescending(t => t.CreatedAt)
                .Take(20)
                .ToListAsync(ct);
            purchasedCategoryIds = purchases.Select(p => p.Product.CategoryId).ToHashSet();
        }

        var coldStart = string.IsNullOrEmpty(userId)
            || (favoriteCategoryIds.Count == 0 && purchasedCategoryIds.Count == 0 && preferred.Count == 0);

        if (preferred.Count > 0)
        {
            foreach (var id in preferred)
            {
                favoriteCategoryIds.Add(id);
            }

            coldStart = false;
        }

        var candidates = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .Where(p => p.Status == ProductStatus.Active)
            .Where(p => string.IsNullOrEmpty(userId) || p.SellerId != userId)
            .OrderByDescending(p => p.CreatedAt)
            .Take(120)
            .ToListAsync(ct);

        var scored = candidates.Select(p =>
            {
                double score = 0;
                var reasons = new List<string>();

                if (favoriteCategoryIds.Contains(p.CategoryId))
                {
                    score += 40;
                    reasons.Add($"Matches your interest in {p.Category.Name}");
                }
                else if (purchasedCategoryIds.Contains(p.CategoryId))
                {
                    score += 30;
                    reasons.Add($"Similar to categories you've bought");
                }

                if (avgFavoritePrice.HasValue)
                {
                    var diff = Math.Abs(p.Price - avgFavoritePrice.Value) / Math.Max(avgFavoritePrice.Value, 1);
                    if (diff <= 0.35m)
                    {
                        score += 20;
                        reasons.Add("Within your usual budget");
                    }
                    else if (diff <= 0.7m)
                    {
                        score += 8;
                    }
                }

                if (!string.IsNullOrWhiteSpace(userLocation) &&
                    string.Equals(p.Location, userLocation, StringComparison.OrdinalIgnoreCase))
                {
                    score += 12;
                    reasons.Add($"Near {p.Location}");
                }

                score += Math.Min(10, p.ViewCount / 5.0);
                var ageDays = (DateTime.UtcNow - p.CreatedAt).TotalDays;
                score += ageDays <= 7 ? 10 : ageDays <= 30 ? 5 : 0;
                score += (double)Math.Min(8, p.Seller.TrustScore);

                if (favoriteProductIds.Contains(p.Id))
                {
                    score -= 100; // already favorited — deprioritize
                }

                return new
                {
                    Product = p,
                    Score = score,
                    Reason = reasons.FirstOrDefault() ?? "Popular and recently listed"
                };
            })
            .Where(x => x.Score > 0 || coldStart)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Product.CreatedAt)
            .Take(8)
            .ToList();

        if (coldStart && scored.Count == 0)
        {
            scored = candidates
                .OrderByDescending(p => p.ViewCount)
                .ThenByDescending(p => p.CreatedAt)
                .Take(8)
                .Select(p => new
                {
                    Product = p,
                    Score = 1.0,
                    Reason = "Popular on TrustLoop right now"
                })
                .ToList();
        }

        var items = scored.Select(x => new RecommendedProductDto
        {
            Product = MapList(x.Product),
            Reason = x.Reason,
            Score = Math.Round(x.Score, 2)
        }).ToList();

        return new AiRecommendationResponse
        {
            Items = items,
            Summary = coldStart
                ? "New to TrustLoop? Pick categories you like for better recommendations."
                : "Based on your recent activity",
            ColdStart = coldStart,
            AiAvailable = true
        };
    }

    private static ProductListDto MapList(Models.Entities.Product p)
    {
        var primary = p.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).FirstOrDefault();
        return new ProductListDto
        {
            Id = p.Id,
            Title = p.Title,
            Price = p.Price,
            PrimaryImage = primary?.ImageUrl,
            Condition = p.Condition,
            Status = p.Status,
            Location = p.Location,
            CategoryName = p.Category.Name,
            SellerName = p.Seller.Name,
            TrustScore = p.Seller.TrustScore,
            CreatedAt = p.CreatedAt,
            IsFavorite = false
        };
    }
}
