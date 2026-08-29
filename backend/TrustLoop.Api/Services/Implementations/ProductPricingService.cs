using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class ProductPricingService : IProductPricingService
{
    private readonly AppDbContext _db;

    public ProductPricingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(List<ComparableListingDto> Comparables, decimal? Min, decimal? Max, decimal? Median, bool Insufficient)>
        GetComparablesAsync(
            Guid? categoryId,
            string? brand,
            string? model,
            ProductCondition? condition,
            string? location,
            CancellationToken ct = default)
    {
        var query = _db.Products.AsNoTracking()
            .Where(p => p.Status == ProductStatus.Active || p.Status == ProductStatus.Sold || p.Status == ProductStatus.Reserved);

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(brand))
        {
            var b = brand.Trim().ToLower();
            query = query.Where(p => p.Brand != null && p.Brand.ToLower().Contains(b));
        }

        if (!string.IsNullOrWhiteSpace(model))
        {
            var m = model.Trim().ToLower();
            query = query.Where(p =>
                (p.Model != null && p.Model.ToLower().Contains(m)) ||
                p.Title.ToLower().Contains(m));
        }

        if (condition.HasValue)
        {
            query = query.Where(p => p.Condition == condition.Value);
        }

        if (!string.IsNullOrWhiteSpace(location))
        {
            var loc = location.Trim().ToLower();
            query = query.Where(p => p.Location != null && p.Location.ToLower() == loc);
        }

        var items = await query
            .OrderByDescending(p => p.UpdatedAt)
            .Take(40)
            .Select(p => new ComparableListingDto
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                Condition = p.Condition.ToString(),
                Location = p.Location,
                Status = p.Status.ToString()
            })
            .ToListAsync(ct);

        // Relax filters if too few
        if (items.Count < 3 && (!string.IsNullOrWhiteSpace(brand) || !string.IsNullOrWhiteSpace(model) || condition.HasValue))
        {
            var relaxed = _db.Products.AsNoTracking()
                .Where(p => p.Status == ProductStatus.Active || p.Status == ProductStatus.Sold);

            if (categoryId.HasValue)
            {
                relaxed = relaxed.Where(p => p.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(brand))
            {
                var b = brand.Trim().ToLower();
                relaxed = relaxed.Where(p =>
                    (p.Brand != null && p.Brand.ToLower().Contains(b)) ||
                    p.Title.ToLower().Contains(b));
            }
            else if (!string.IsNullOrWhiteSpace(model))
            {
                var m = model.Trim().ToLower();
                relaxed = relaxed.Where(p => p.Title.ToLower().Contains(m));
            }

            items = await relaxed
                .OrderByDescending(p => p.UpdatedAt)
                .Take(40)
                .Select(p => new ComparableListingDto
                {
                    Id = p.Id,
                    Title = p.Title,
                    Price = p.Price,
                    Condition = p.Condition.ToString(),
                    Location = p.Location,
                    Status = p.Status.ToString()
                })
                .ToListAsync(ct);
        }

        if (items.Count < 3)
        {
            return (items, null, null, null, true);
        }

        var prices = items.Select(i => i.Price).OrderBy(p => p).ToList();
        var min = prices.First();
        var max = prices.Last();
        var median = prices[prices.Count / 2];
        return (items.Take(12).ToList(), min, max, median, false);
    }
}

public class ListingAnalysisService : IListingAnalysisService
{
    public AiListingAnalyzerResponse AnalyzeHeuristically(AiListingAnalyzerRequest request)
    {
        var good = new List<string>();
        var missing = new List<string>();
        var suggestions = new List<string>();
        var score = 20;

        if (!string.IsNullOrWhiteSpace(request.Title) && request.Title.Trim().Length >= 8)
        {
            good.Add("Clear title");
            score += 15;
        }
        else
        {
            missing.Add("Title clarity");
            suggestions.Add("Add a clear title with brand and model.");
        }

        if (!string.IsNullOrWhiteSpace(request.Description) && request.Description.Trim().Length >= 40)
        {
            good.Add("Description provided");
            score += 15;
        }
        else
        {
            missing.Add("Description completeness");
            suggestions.Add("Add more product details for buyer confidence.");
        }

        if (request.Price is > 0)
        {
            good.Add("Price provided");
            score += 10;
        }
        else
        {
            missing.Add("Price information");
        }

        if (request.Condition.HasValue)
        {
            good.Add("Condition included");
            score += 10;
        }
        else
        {
            missing.Add("Condition clarity");
        }

        if (!string.IsNullOrWhiteSpace(request.Brand) || !string.IsNullOrWhiteSpace(request.Model))
        {
            good.Add("Brand/model present");
            score += 10;
        }
        else
        {
            missing.Add("Brand/model");
        }

        if (!string.IsNullOrWhiteSpace(request.Location))
        {
            good.Add("Location included");
            score += 5;
        }
        else
        {
            missing.Add("Location");
        }

        if (request.ImageCount > 0)
        {
            good.Add(request.ImageCount >= 3 ? "Multiple images" : "Image included");
            score += request.ImageCount >= 3 ? 10 : 5;
        }
        else
        {
            missing.Add("Images");
            suggestions.Add("Add clear photos from multiple angles.");
        }

        var text = $"{request.Title} {request.Description}".ToLowerInvariant();
        if (Regex.IsMatch(text, @"battery|ဘက်ထရီ|health|%"))
        {
            good.Add("Battery/health details");
            score += 5;
        }
        else if (text.Contains("iphone") || text.Contains("phone") || text.Contains("laptop"))
        {
            missing.Add("Important specifications (e.g. battery/storage)");
            suggestions.Add("Add battery health or storage details to improve buyer confidence.");
        }

        if (Regex.IsMatch(text, @"\b(ssd|ram|gb|tb|storage)\b"))
        {
            good.Add("Key specifications mentioned");
            score += 5;
        }

        score = Math.Clamp(score, 0, 100);
        return new AiListingAnalyzerResponse
        {
            Score = score,
            Good = good,
            Missing = missing,
            Suggestions = suggestions,
            AiAvailable = true
        };
    }
}
