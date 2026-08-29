using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class ProductImageService : IProductImageService
{
    private static readonly HashSet<string> AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly HashSet<string> AllowedContentTypes =
        ["image/jpeg", "image/png", "image/webp"];

    private const long MaxBytes = 5 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ProductImageService> _logger;

    public ProductImageService(AppDbContext db, IWebHostEnvironment env, ILogger<ProductImageService> logger)
    {
        _db = db;
        _env = env;
        _logger = logger;
    }

    public async Task<(bool Success, ProductImageDto? Data, string Message)> UploadAsync(
        Guid productId, IFormFile file, string userId, bool isAdmin)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
        {
            return (false, null, "Product not found.");
        }

        if (product.SellerId != userId && !isAdmin)
        {
            return (false, null, "You are not allowed to upload images for this product.");
        }

        if (file.Length <= 0)
        {
            return (false, null, "Empty file.");
        }

        if (file.Length > MaxBytes)
        {
            return (false, null, "File exceeds the 5 MB limit.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !AllowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
        {
            return (false, null, "Only jpg, jpeg, png, and webp images are allowed.");
        }

        var uploadsRoot = Path.Combine(_env.ContentRootPath, "uploads", "products", productId.ToString());
        Directory.CreateDirectory(uploadsRoot);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var physicalPath = Path.Combine(uploadsRoot, fileName);
        await using (var stream = new FileStream(physicalPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var relativeUrl = $"/uploads/products/{productId}/{fileName}";
        var isPrimary = product.Images.Count == 0 || product.Images.All(i => !i.IsPrimary);
        var displayOrder = product.Images.Count == 0 ? 0 : product.Images.Max(i => i.DisplayOrder) + 1;

        var image = new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            ImageUrl = relativeUrl,
            IsPrimary = isPrimary,
            DisplayOrder = displayOrder
        };

        _db.ProductImages.Add(image);
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("Image {ImageId} uploaded for product {ProductId}", image.Id, productId);

        return (true, new ProductImageDto
        {
            Id = image.Id,
            ImageUrl = image.ImageUrl,
            IsPrimary = image.IsPrimary,
            DisplayOrder = image.DisplayOrder
        }, "Image uploaded.");
    }

    public async Task<(bool Success, string Message)> DeleteAsync(
        Guid productId, Guid imageId, string userId, bool isAdmin)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
        {
            return (false, "Product not found.");
        }

        if (product.SellerId != userId && !isAdmin)
        {
            return (false, "You are not allowed to delete images for this product.");
        }

        var image = product.Images.FirstOrDefault(i => i.Id == imageId);
        if (image is null)
        {
            return (false, "Image not found.");
        }

        TryDeleteFile(image.ImageUrl);
        _db.ProductImages.Remove(image);

        if (image.IsPrimary)
        {
            var next = product.Images
                .Where(i => i.Id != imageId)
                .OrderBy(i => i.DisplayOrder)
                .FirstOrDefault();
            if (next is not null)
            {
                next.IsPrimary = true;
            }
        }

        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Image deleted.");
    }

    public async Task<(bool Success, string Message)> SetPrimaryAsync(
        Guid productId, Guid imageId, string userId, bool isAdmin)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
        {
            return (false, "Product not found.");
        }

        if (product.SellerId != userId && !isAdmin)
        {
            return (false, "You are not allowed to modify this product.");
        }

        if (!product.Images.Any(i => i.Id == imageId))
        {
            return (false, "Image not found.");
        }

        foreach (var img in product.Images)
        {
            img.IsPrimary = img.Id == imageId;
        }

        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (true, "Primary image updated.");
    }

    private void TryDeleteFile(string imageUrl)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/uploads/", StringComparison.Ordinal))
            {
                return;
            }

            var relative = imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var path = Path.Combine(_env.ContentRootPath, relative);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete image file {Url}", imageUrl);
        }
    }
}
