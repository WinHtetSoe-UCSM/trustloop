namespace TrustLoop.Api.Models.Entities;

public class Conversation
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string BuyerId { get; set; } = string.Empty;
    public string SellerId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;

    public Product Product { get; set; } = null!;
    public ApplicationUser Buyer { get; set; } = null!;
    public ApplicationUser Seller { get; set; } = null!;
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
