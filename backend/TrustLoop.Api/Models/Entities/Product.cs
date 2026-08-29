using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Models.Entities;

public class Product
{
    public Guid Id { get; set; }
    public string SellerId { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ProductCondition Condition { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Location { get; set; }
    public ProductStatus Status { get; set; } = ProductStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int ViewCount { get; set; }
    public decimal TrustScore { get; set; }
    public decimal? AIPriceEstimate { get; set; }

    public ApplicationUser Seller { get; set; } = null!;
    public Category Category { get; set; } = null!;
    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    public ICollection<Offer> Offers { get; set; } = new List<Offer>();
    public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Report> Reports { get; set; } = new List<Report>();
}
