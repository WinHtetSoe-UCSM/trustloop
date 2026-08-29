using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Models.Entities;

public class Report
{
    public Guid Id { get; set; }
    public string ReporterId { get; set; } = string.Empty;
    public Guid? ProductId { get; set; }
    public string? ReportedUserId { get; set; }
    public ReportReason Reason { get; set; }
    public string? Description { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }

    public ApplicationUser Reporter { get; set; } = null!;
    public Product? Product { get; set; }
    public ApplicationUser? ReportedUser { get; set; }
}
