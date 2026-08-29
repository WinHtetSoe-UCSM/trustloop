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

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
