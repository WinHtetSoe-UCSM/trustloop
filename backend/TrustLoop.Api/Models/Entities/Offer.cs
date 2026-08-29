using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Models.Entities;

public class Offer
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string BuyerId { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? Message { get; set; }
    public OfferStatus Status { get; set; } = OfferStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public Guid? ParentOfferId { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;

    public Product Product { get; set; } = null!;
    public ApplicationUser Buyer { get; set; } = null!;
    public ApplicationUser Seller { get; set; } = null!;
    public Offer? ParentOffer { get; set; }
    public ICollection<Offer> CounterOffers { get; set; } = new List<Offer>();
    public Transaction? Transaction { get; set; }
}
