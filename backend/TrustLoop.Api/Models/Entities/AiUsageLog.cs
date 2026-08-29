namespace TrustLoop.Api.Models.Entities;

public class AiUsageLog
{
    public Guid Id { get; set; }
    public string? UserId { get; set; }
    public string Feature { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool Success { get; set; }
    public int DurationMs { get; set; }
    public int? TokenUsage { get; set; }
    public string? ErrorCode { get; set; }
}
