using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Services.Interfaces;

public interface IAiService
{
    Task<AiChatResponse> ChatAsync(AiChatRequest request, string? userId, CancellationToken ct = default);
    Task<AiPriceEstimateResponse> EstimatePriceAsync(AiPriceEstimateRequest request, string? userId, CancellationToken ct = default);
    Task<AiListingAssistantResponse> GenerateListingAsync(AiListingAssistantRequest request, string? userId, CancellationToken ct = default);
    Task<AiListingAnalyzerResponse> AnalyzeListingAsync(AiListingAnalyzerRequest request, string? userId, CancellationToken ct = default);
    Task<AiRiskAnalysisResponse> AnalyzeRiskAsync(AiRiskAnalysisRequest request, string? userId, CancellationToken ct = default);
    Task<AiSearchIntentResponse> SearchIntentAsync(AiSearchIntentRequest request, string? userId, CancellationToken ct = default);
    Task<AiRecommendationResponse> GetRecommendationsAsync(string? userId, IEnumerable<Guid>? preferredCategoryIds, CancellationToken ct = default);
}

public interface IProductPricingService
{
    Task<(List<ComparableListingDto> Comparables, decimal? Min, decimal? Max, decimal? Median, bool Insufficient)>
        GetComparablesAsync(
            Guid? categoryId,
            string? brand,
            string? model,
            ProductCondition? condition,
            string? location,
            CancellationToken ct = default);
}

public interface IRecommendationService
{
    Task<AiRecommendationResponse> GetRecommendationsAsync(
        string? userId,
        IEnumerable<Guid>? preferredCategoryIds,
        CancellationToken ct = default);
}

public interface IListingAnalysisService
{
    AiListingAnalyzerResponse AnalyzeHeuristically(AiListingAnalyzerRequest request);
}
