using System.ComponentModel.DataAnnotations;
using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Models.DTOs;

public class ProductListDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? PrimaryImage { get; set; }
    public ProductCondition Condition { get; set; }
    public ProductStatus Status { get; set; }
    public string? Location { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public decimal TrustScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsFavorite { get; set; }
}

public class ProductDetailDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ProductCondition Condition { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Location { get; set; }
    public ProductStatus Status { get; set; }
    public int ViewCount { get; set; }
    public decimal TrustScore { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public SellerSummaryDto Seller { get; set; } = null!;
    public CategorySummaryDto Category { get; set; } = null!;
    public List<ProductImageDto> Images { get; set; } = [];
    public bool IsFavorite { get; set; }
    public bool IsOwner { get; set; }
}

public class SellerSummaryDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ProfileImage { get; set; }
    public decimal TrustScore { get; set; }
    public bool IsVerified { get; set; }
}

public class CategorySummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Icon { get; set; }
}

public class CategoryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int ProductCount { get; set; }
}

public class ProductImageDto
{
    public Guid Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}

public class CreateProductDto
{
    [Required]
    public Guid CategoryId { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(5000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }

    [Required]
    public ProductCondition Condition { get; set; }

    [StringLength(100)]
    public string? Brand { get; set; }

    [StringLength(100)]
    public string? Model { get; set; }

    [Required]
    [StringLength(200)]
    public string Location { get; set; } = string.Empty;
}

public class UpdateProductDto
{
    [Required]
    public Guid CategoryId { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(5000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }

    [Required]
    public ProductCondition Condition { get; set; }

    [StringLength(100)]
    public string? Brand { get; set; }

    [StringLength(100)]
    public string? Model { get; set; }

    [Required]
    [StringLength(200)]
    public string Location { get; set; } = string.Empty;

    public ProductStatus? Status { get; set; }

    public Guid? PrimaryImageId { get; set; }
}

public class ProductQueryParams
{
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public string? Location { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public ProductCondition? Condition { get; set; }
    public string Sort { get; set; } = "newest";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SellerId { get; set; }
    public bool IncludeInactive { get; set; }
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
}

public class SetPrimaryImageDto
{
    [Required]
    public Guid ImageId { get; set; }
}
