using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class ProductService : IProductService
{
    private readonly AppDbContext _db;
    private readonly ILogger<ProductService> _logger;

    public ProductService(AppDbContext db, ILogger<ProductService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<ProductListDto>> GetProductsAsync(ProductQueryParams query, string? currentUserId)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 50 ? 20 : query.PageSize;

        var products = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .AsQueryable();

        if (!query.IncludeInactive || string.IsNullOrEmpty(query.SellerId))
        {
            products = products.Where(p => p.Status == ProductStatus.Active);
        }

        if (!string.IsNullOrWhiteSpace(query.SellerId))
        {
            products = products.Where(p => p.SellerId == query.SellerId);
            if (query.IncludeInactive && currentUserId == query.SellerId)
            {
                // owner viewing own listings — already filtered by seller
            }
            else if (!query.IncludeInactive)
            {
                products = products.Where(p => p.Status == ProductStatus.Active);
            }
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            products = products.Where(p =>
                p.Title.ToLower().Contains(term) ||
                p.Description.ToLower().Contains(term) ||
                (p.Brand != null && p.Brand.ToLower().Contains(term)) ||
                (p.Model != null && p.Model.ToLower().Contains(term)));
        }

        if (query.CategoryId.HasValue)
        {
            products = products.Where(p => p.CategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Location))
        {
            var location = query.Location.Trim().ToLower();
            products = products.Where(p => p.Location != null && p.Location.ToLower() == location);
        }

        if (query.MinPrice.HasValue)
        {
            products = products.Where(p => p.Price >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            products = products.Where(p => p.Price <= query.MaxPrice.Value);
        }

        if (query.Condition.HasValue)
        {
            products = products.Where(p => p.Condition == query.Condition.Value);
        }

        products = (query.Sort?.ToLowerInvariant()) switch
        {
            "price_asc" => products.OrderBy(p => p.Price).ThenByDescending(p => p.CreatedAt),
            "price_desc" => products.OrderByDescending(p => p.Price).ThenByDescending(p => p.CreatedAt),
            "most_viewed" => products.OrderByDescending(p => p.ViewCount).ThenByDescending(p => p.CreatedAt),
            "relevance" when !string.IsNullOrWhiteSpace(query.Search) =>
                products.OrderByDescending(p => p.Title.ToLower().Contains(query.Search!.Trim().ToLower()))
                    .ThenByDescending(p => p.CreatedAt),
            _ => products.OrderByDescending(p => p.CreatedAt)
        };

        var totalItems = await products.CountAsync();
        var items = await products
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        HashSet<Guid> favoriteIds = [];
        if (!string.IsNullOrEmpty(currentUserId) && items.Count > 0)
        {
            var ids = items.Select(i => i.Id).ToList();
            favoriteIds = (await _db.Favorites.AsNoTracking()
                .Where(f => f.UserId == currentUserId && ids.Contains(f.ProductId))
                .Select(f => f.ProductId)
                .ToListAsync()).ToHashSet();
        }

        return new PagedResult<ProductListDto>
        {
            Items = items.Select(p => MapList(p, favoriteIds.Contains(p.Id))).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    public async Task<ProductDetailDto?> GetProductByIdAsync(Guid id, string? currentUserId)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            return null;
        }

        var isOwner = currentUserId == product.SellerId;
        if (product.Status != ProductStatus.Active && !isOwner)
        {
            return null;
        }

        if (!isOwner)
        {
            product.ViewCount += 1;
            product.UpdatedAt = product.UpdatedAt; // keep updatedAt unchanged for view bumps
            await _db.SaveChangesAsync();
        }

        var isFavorite = false;
        if (!string.IsNullOrEmpty(currentUserId))
        {
            isFavorite = await _db.Favorites.AnyAsync(f => f.UserId == currentUserId && f.ProductId == id);
        }

        return MapDetail(product, isFavorite, isOwner);
    }

    public async Task<(bool Success, ProductDetailDto? Data, string Message, List<string>? Errors)> CreateAsync(
        CreateProductDto dto, string sellerId)
    {
        var categoryExists = await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId);
        if (!categoryExists)
        {
            return (false, null, "Invalid category.", ["Category does not exist."]);
        }

        var seller = await _db.Users.FindAsync(sellerId);
        if (seller is null)
        {
            return (false, null, "Seller not found.", null);
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            SellerId = sellerId,
            CategoryId = dto.CategoryId,
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Price = dto.Price,
            Condition = dto.Condition,
            Brand = string.IsNullOrWhiteSpace(dto.Brand) ? null : dto.Brand.Trim(),
            Model = string.IsNullOrWhiteSpace(dto.Model) ? null : dto.Model.Trim(),
            Location = dto.Location.Trim(),
            Status = ProductStatus.Active,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            TrustScore = seller.TrustScore
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Product {ProductId} created by {SellerId}", product.Id, sellerId);

        var created = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstAsync(p => p.Id == product.Id);

        return (true, MapDetail(created, false, true), "Product created.", null);
    }

    public async Task<(bool Success, ProductDetailDto? Data, string Message, List<string>? Errors)> UpdateAsync(
        Guid id, UpdateProductDto dto, string userId, bool isAdmin)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            return (false, null, "Product not found.", null);
        }

        if (product.SellerId != userId && !isAdmin)
        {
            return (false, null, "You are not allowed to update this product.", null);
        }

        if (!await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
        {
            return (false, null, "Invalid category.", ["Category does not exist."]);
        }

        product.CategoryId = dto.CategoryId;
        product.Title = dto.Title.Trim();
        product.Description = dto.Description.Trim();
        product.Price = dto.Price;
        product.Condition = dto.Condition;
        product.Brand = string.IsNullOrWhiteSpace(dto.Brand) ? null : dto.Brand.Trim();
        product.Model = string.IsNullOrWhiteSpace(dto.Model) ? null : dto.Model.Trim();
        product.Location = dto.Location.Trim();
        product.UpdatedAt = DateTime.UtcNow;

        if (dto.Status.HasValue)
        {
            product.Status = dto.Status.Value;
        }

        if (dto.PrimaryImageId.HasValue)
        {
            var images = product.Images.ToList();
            if (!images.Any(i => i.Id == dto.PrimaryImageId.Value))
            {
                return (false, null, "Primary image not found on this product.", null);
            }

            foreach (var image in images)
            {
                image.IsPrimary = image.Id == dto.PrimaryImageId.Value;
            }
        }

        await _db.SaveChangesAsync();

        await _db.Entry(product).Reference(p => p.Category).LoadAsync();

        return (true, MapDetail(product, false, true), "Product updated.", null);
    }

    public async Task<(bool Success, string Message)> DeleteAsync(Guid id, string userId, bool isAdmin)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
        {
            return (false, "Product not found.");
        }

        if (product.SellerId != userId && !isAdmin)
        {
            return (false, "You are not allowed to delete this product.");
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Product {ProductId} deleted by {UserId}", id, userId);
        return (true, "Product deleted.");
    }

    public async Task<PagedResult<ProductListDto>> GetMyListingsAsync(string sellerId, int page, int pageSize)
    {
        return await GetProductsAsync(new ProductQueryParams
        {
            SellerId = sellerId,
            IncludeInactive = true,
            Page = page,
            PageSize = pageSize,
            Sort = "newest"
        }, sellerId);
    }

    private static ProductListDto MapList(Product p, bool isFavorite) => new()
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
        IsFavorite = isFavorite
    };

    private static ProductDetailDto MapDetail(Product p, bool isFavorite, bool isOwner) => new()
    {
        Id = p.Id,
        Title = p.Title,
        Description = p.Description,
        Price = p.Price,
        Condition = p.Condition,
        Brand = p.Brand,
        Model = p.Model,
        Location = p.Location,
        Status = p.Status,
        ViewCount = p.ViewCount,
        TrustScore = p.TrustScore,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        Seller = new SellerSummaryDto
        {
            Id = p.Seller.Id,
            Name = p.Seller.Name,
            ProfileImage = p.Seller.ProfileImage,
            TrustScore = p.Seller.TrustScore,
            IsVerified = p.Seller.IsVerified
        },
        Category = new CategorySummaryDto
        {
            Id = p.Category.Id,
            Name = p.Category.Name,
            Slug = p.Category.Slug,
            Icon = p.Category.Icon
        },
        Images = p.Images
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.DisplayOrder)
            .Select(i => new ProductImageDto
            {
                Id = i.Id,
                ImageUrl = i.ImageUrl,
                IsPrimary = i.IsPrimary,
                DisplayOrder = i.DisplayOrder
            }).ToList(),
        IsFavorite = isFavorite,
        IsOwner = isOwner
    };
}
