namespace TrustLoop.Api.Models.DTOs;

public class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? ProfileImage { get; set; }
    public string? Bio { get; set; }
    public string? Location { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsVerified { get; set; }
    public decimal TrustScore { get; set; }
    public bool IsSuspended { get; set; }
    public List<string> Roles { get; set; } = [];
}
