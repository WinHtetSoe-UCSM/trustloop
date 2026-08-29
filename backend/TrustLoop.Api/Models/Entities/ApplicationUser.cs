using Microsoft.AspNetCore.Identity;

namespace TrustLoop.Api.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public string Name { get; set; } = string.Empty;
    public string? ProfileImage { get; set; }
    public string? Bio { get; set; }
    public string? Location { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsVerified { get; set; }
    public decimal TrustScore { get; set; }
    public bool IsSuspended { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public string? SuspendReason { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    public ICollection<Offer> OffersAsBuyer { get; set; } = new List<Offer>();
    public ICollection<Offer> OffersAsSeller { get; set; } = new List<Offer>();
    public ICollection<Conversation> ConversationsAsBuyer { get; set; } = new List<Conversation>();
    public ICollection<Conversation> ConversationsAsSeller { get; set; } = new List<Conversation>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
    public ICollection<Transaction> TransactionsAsBuyer { get; set; } = new List<Transaction>();
    public ICollection<Transaction> TransactionsAsSeller { get; set; } = new List<Transaction>();
    public ICollection<Review> ReviewsWritten { get; set; } = new List<Review>();
    public ICollection<Review> ReviewsReceived { get; set; } = new List<Review>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<Report> ReportsFiled { get; set; } = new List<Report>();
    public ICollection<Report> ReportsAgainst { get; set; } = new List<Report>();
}
