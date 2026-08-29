using System.ComponentModel.DataAnnotations;
using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Models.DTOs;

public class AdminDashboardDto
{
    public int UsersCount { get; set; }
    public int SuspendedUsersCount { get; set; }
    public int ProductsCount { get; set; }
    public int ActiveProductsCount { get; set; }
    public int HiddenProductsCount { get; set; }
    public int PendingReportsCount { get; set; }
    public int TransactionsCount { get; set; }
    public int CompletedTransactionsCount { get; set; }
    public int ReviewsCount { get; set; }
    public int OffersCount { get; set; }
    public int PendingOffersCount { get; set; }
    public int AiRequestsLast24h { get; set; }
    public int AiFailuresLast24h { get; set; }
    public List<AdminReportListItemDto> PendingReports { get; set; } = [];
    public List<AdminActivityItemDto> RecentActivity { get; set; } = [];
}

public class AdminActivityItemDto
{
    public string Type { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? ReferenceId { get; set; }
}

public class AdminUserListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal TrustScore { get; set; }
    public bool IsVerified { get; set; }
    public bool IsSuspended { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ListingsCount { get; set; }
    public int ReportsAgainstCount { get; set; }
    public int CompletedTransactionsCount { get; set; }
    public List<string> Roles { get; set; } = [];
}

public class AdminUserDetailDto : AdminUserListItemDto
{
    public string? Location { get; set; }
    public string? Bio { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public string? SuspendReason { get; set; }
    public List<ProductListDto> RecentListings { get; set; } = [];
    public List<AdminReportListItemDto> RecentReports { get; set; } = [];
}

public class SuspendUserRequest
{
    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class AdminProductListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ProductStatus Status { get; set; }
    public string SellerId { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ReportCount { get; set; }
}

public class ModerateProductRequest
{
    [Required]
    public ProductStatus Status { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }
}

public class AdminReportListItemDto
{
    public Guid Id { get; set; }
    public string ReporterId { get; set; } = string.Empty;
    public string ReporterName { get; set; } = string.Empty;
    public Guid? ProductId { get; set; }
    public string? ProductTitle { get; set; }
    public string? ReportedUserId { get; set; }
    public string? ReportedUserName { get; set; }
    public ReportReason Reason { get; set; }
    public string? Description { get; set; }
    public ReportStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

public class ModerateReportRequest
{
    [Required]
    public ReportStatus Status { get; set; }

    [MaxLength(1000)]
    public string? ResolutionNote { get; set; }
}

public class AdminAiUsageSummaryDto
{
    public int TotalRequests { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public double AverageDurationMs { get; set; }
    public int? TotalTokens { get; set; }
    public List<AdminAiFeatureStatDto> ByFeature { get; set; } = [];
}

public class AdminAiFeatureStatDto
{
    public string Feature { get; set; } = string.Empty;
    public int Count { get; set; }
    public int Failures { get; set; }
    public double AverageDurationMs { get; set; }
}

public class TrustScoreExplanationDto
{
    public decimal Score { get; set; }
    public string Summary { get; set; } = string.Empty;
    public bool IsNewSeller { get; set; }
    public List<TrustScoreFactorDto> Factors { get; set; } = [];
    public string Disclaimer { get; set; } =
        "Trust scores are informational only. They do not guarantee that a seller or listing is safe. Always verify items independently.";
}

public class TrustScoreFactorDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public double Score { get; set; }
    public double Weight { get; set; }
    public string Detail { get; set; } = string.Empty;
    public bool Positive { get; set; }
}
