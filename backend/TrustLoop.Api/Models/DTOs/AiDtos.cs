using System.ComponentModel.DataAnnotations;
using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Models.DTOs;

public class AiChatRequest
{
    [Required, MaxLength(2000)]
    public string Message { get; set; } = string.Empty;

    public Guid? ProductId { get; set; }
    public Guid? ConversationId { get; set; }

    [MaxLength(20)]
    public List<AiChatHistoryItem> History { get; set; } = [];
}

public class AiChatHistoryItem
{
    [Required, MaxLength(20)]
    public string Role { get; set; } = "user";

    [Required, MaxLength(4000)]
    public string Content { get; set; } = string.Empty;
}

public class AiChatResponse
{
    public string Message { get; set; } = string.Empty;
    public string Intent { get; set; } = "general";
    public AiSearchFilters? Filters { get; set; }
    public List<ProductListDto> Products { get; set; } = [];
    public List<string> SuggestedQuestions { get; set; } = [];
    public bool AiAvailable { get; set; } = true;
}

public class AiPriceEstimateRequest
{
    public Guid? CategoryId { get; set; }
    [MaxLength(100)] public string? Category { get; set; }
    [MaxLength(100)] public string? Brand { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    public ProductCondition? Condition { get; set; }
    [MaxLength(100)] public string? Age { get; set; }
    [MaxLength(200)] public string? Usage { get; set; }
    [MaxLength(100)] public string? Storage { get; set; }
    [MaxLength(100)] public string? Ram { get; set; }
    [MaxLength(200)] public string? Location { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
}

public class AiPriceEstimateResponse
{
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? SuggestedPrice { get; set; }
    public string Confidence { get; set; } = "Low";
    public List<string> Reasoning { get; set; } = [];
    public List<ComparableListingDto> Comparables { get; set; } = [];
    public bool InsufficientData { get; set; }
    public string? Message { get; set; }
    public bool AiAvailable { get; set; } = true;
}

public class ComparableListingDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Condition { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class AiListingAssistantRequest
{
    public Guid? CategoryId { get; set; }
    [MaxLength(100)] public string? Category { get; set; }
    [MaxLength(100)] public string? Brand { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    public ProductCondition? Condition { get; set; }
    [Required, MaxLength(5000)] public string RawDescription { get; set; } = string.Empty;
    public decimal? Price { get; set; }
    [MaxLength(200)] public string? Location { get; set; }
    [MaxLength(200)] public string? Title { get; set; }
}

public class AiListingAssistantResponse
{
    public string SuggestedTitle { get; set; } = string.Empty;
    public string SuggestedDescription { get; set; } = string.Empty;
    public List<string> SuggestedHighlights { get; set; } = [];
    public List<string> MissingInformation { get; set; } = [];
    public bool AiAvailable { get; set; } = true;
    public string? Message { get; set; }
}

public class AiListingAnalyzerRequest
{
    [MaxLength(200)] public string? Title { get; set; }
    [MaxLength(5000)] public string? Description { get; set; }
    public decimal? Price { get; set; }
    public ProductCondition? Condition { get; set; }
    [MaxLength(100)] public string? Brand { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    [MaxLength(200)] public string? Location { get; set; }
    public Guid? CategoryId { get; set; }
    public int ImageCount { get; set; }
}

public class AiListingAnalyzerResponse
{
    public int Score { get; set; }
    public List<string> Good { get; set; } = [];
    public List<string> Missing { get; set; } = [];
    public List<string> Suggestions { get; set; } = [];
    public bool AiAvailable { get; set; } = true;
    public string? Message { get; set; }
}

public class AiRiskAnalysisRequest
{
    public Guid? ProductId { get; set; }
    [MaxLength(200)] public string? Title { get; set; }
    [MaxLength(5000)] public string? Description { get; set; }
    public decimal? Price { get; set; }
    public ProductCondition? Condition { get; set; }
    [MaxLength(100)] public string? Brand { get; set; }
    [MaxLength(100)] public string? Model { get; set; }
    [MaxLength(200)] public string? Location { get; set; }
    public Guid? CategoryId { get; set; }
    public string? SellerId { get; set; }
}

public class AiRiskAnalysisResponse
{
    public string RiskLevel { get; set; } = "Low";
    public int Score { get; set; }
    public List<string> Indicators { get; set; } = [];
    public List<string> Recommendations { get; set; } = [];
    public List<string> QuestionsToAsk { get; set; } = [];
    public string? PriceInsight { get; set; }
    public string? SafetyInsight { get; set; }
    public List<ComparableListingDto> Comparables { get; set; } = [];
    public bool AiAvailable { get; set; } = true;
    public string? Message { get; set; }
    public string WhyAmISeeingThis { get; set; } =
        "TrustLoop AI looks for unusual pricing, incomplete details, pressure language, and limited seller history. This is a warning system only.";
}

public class AiSearchIntentRequest
{
    [Required, MaxLength(500)]
    public string Query { get; set; } = string.Empty;
}

public class AiSearchFilters
{
    public string? SearchText { get; set; }
    public string? Category { get; set; }
    public Guid? CategoryId { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinPrice { get; set; }
    public List<string> Conditions { get; set; } = [];
    public string? Location { get; set; }
    public List<string> Keywords { get; set; } = [];
    public string? Brand { get; set; }
    public string? Model { get; set; }
}

public class AiSearchIntentResponse
{
    public AiSearchFilters Filters { get; set; } = new();
    public List<ProductListDto> Products { get; set; } = [];
    public string? Explanation { get; set; }
    public bool AiAvailable { get; set; } = true;
}

public class AiRecommendationResponse
{
    public List<RecommendedProductDto> Items { get; set; } = [];
    public string? Summary { get; set; }
    public bool ColdStart { get; set; }
    public bool AiAvailable { get; set; } = true;
}

public class RecommendedProductDto
{
    public ProductListDto Product { get; set; } = null!;
    public string? Reason { get; set; }
    public double Score { get; set; }
}
