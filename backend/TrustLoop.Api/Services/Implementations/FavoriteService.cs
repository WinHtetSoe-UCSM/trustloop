using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class FavoriteService : IFavoriteService
{
    private readonly AppDbContext _db;
    private readonly ILogger<FavoriteService> _logger;

    public FavoriteService(AppDbContext db, ILogger<FavoriteService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<(bool Success, string Message)> AddAsync(string userId, Guid productId)
    {
        var product = await _db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId && p.Status == ProductStatus.Active);

        if (product is null)
        {
            return (false, "Product not found.");
        }

        var exists = await _db.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId);
        if (exists)
        {
            return (true, "Already favorited.");
        }

        _db.Favorites.Add(new Favorite
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProductId = productId,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return (true, "Added to favorites.");
    }

    public async Task<(bool Success, string Message)> RemoveAsync(string userId, Guid productId)
    {
        var favorite = await _db.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId);

        if (favorite is null)
        {
            return (true, "Favorite already removed.");
        }

        _db.Favorites.Remove(favorite);
        await _db.SaveChangesAsync();
        return (true, "Removed from favorites.");
    }

    public async Task<PagedResult<ProductListDto>> GetFavoritesAsync(string userId, int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Favorites
            .AsNoTracking()
            .Where(f => f.UserId == userId);

        var baseQuery = query
            .Join(_db.Products.Where(p => p.Status == ProductStatus.Active),
                f => f.ProductId,
                p => p.Id,
                (f, p) => new { f.CreatedAt, Product = p })
            .OrderByDescending(x => x.CreatedAt);

        var totalItems = await baseQuery.CountAsync();

        var rows = await baseQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => x.Product.Id)
            .ToListAsync();

        var products = await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .Where(p => rows.Contains(p.Id))
            .ToListAsync();

        var ordered = rows.Select(id => products.First(p => p.Id == id)).ToList();

        return new PagedResult<ProductListDto>
        {
            Items = ordered.Select(p => new ProductListDto
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                PrimaryImage = p.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
                Condition = p.Condition,
                Status = p.Status,
                Location = p.Location,
                CategoryName = p.Category.Name,
                SellerName = p.Seller.Name,
                TrustScore = p.TrustScore,
                CreatedAt = p.CreatedAt,
                IsFavorite = true
            }).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    public async Task<bool> IsFavoriteAsync(string userId, Guid productId)
    {
        return await _db.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId);
    }
}
