namespace TrustLoop.Api.Models.Entities;

public class Review
{
    public Guid Id { get; set; }
    public string ReviewerId { get; set; } = string.Empty;
    public string ReviewedUserId { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public Guid TransactionId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser Reviewer { get; set; } = null!;
    public ApplicationUser ReviewedUser { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public Transaction Transaction { get; set; } = null!;
}
