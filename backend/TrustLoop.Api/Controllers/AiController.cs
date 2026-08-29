using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Route("api/ai")]
[EnableRateLimiting("ai")]
public class AiController : ControllerBase
{
    private readonly IAiService _ai;

    public AiController(IAiService ai)
    {
        _ai = ai;
    }

    [HttpPost("chat")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AiChatResponse>>> Chat([FromBody] AiChatRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AiChatResponse>.Fail("Invalid request.", ModelErrors()));
        }

        var data = await _ai.ChatAsync(request, CurrentUserId(), ct);
        return Ok(ApiResponse<AiChatResponse>.Ok(data));
    }

    [HttpPost("price-estimate")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AiPriceEstimateResponse>>> PriceEstimate([FromBody] AiPriceEstimateRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AiPriceEstimateResponse>.Fail("Invalid request.", ModelErrors()));
        }

        var data = await _ai.EstimatePriceAsync(request, CurrentUserId(), ct);
        return Ok(ApiResponse<AiPriceEstimateResponse>.Ok(data));
    }

    [HttpPost("listing-assistant")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<AiListingAssistantResponse>>> ListingAssistant([FromBody] AiListingAssistantRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AiListingAssistantResponse>.Fail("Invalid request.", ModelErrors()));
        }

        var data = await _ai.GenerateListingAsync(request, CurrentUserId(), ct);
        return Ok(ApiResponse<AiListingAssistantResponse>.Ok(data));
    }

    [HttpPost("listing-analyzer")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<AiListingAnalyzerResponse>>> ListingAnalyzer([FromBody] AiListingAnalyzerRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AiListingAnalyzerResponse>.Fail("Invalid request.", ModelErrors()));
        }

        var data = await _ai.AnalyzeListingAsync(request, CurrentUserId(), ct);
        return Ok(ApiResponse<AiListingAnalyzerResponse>.Ok(data));
    }

    [HttpPost("risk-analysis")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AiRiskAnalysisResponse>>> RiskAnalysis([FromBody] AiRiskAnalysisRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AiRiskAnalysisResponse>.Fail("Invalid request.", ModelErrors()));
        }

        if (request.ProductId is null && string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(ApiResponse<AiRiskAnalysisResponse>.Fail("ProductId or Title is required."));
        }

        var data = await _ai.AnalyzeRiskAsync(request, CurrentUserId(), ct);
        return Ok(ApiResponse<AiRiskAnalysisResponse>.Ok(data));
    }

    [HttpPost("search")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AiSearchIntentResponse>>> Search([FromBody] AiSearchIntentRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AiSearchIntentResponse>.Fail("Invalid request.", ModelErrors()));
        }

        var data = await _ai.SearchIntentAsync(request, CurrentUserId(), ct);
        return Ok(ApiResponse<AiSearchIntentResponse>.Ok(data));
    }

    [HttpGet("recommendations")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AiRecommendationResponse>>> Recommendations(
        [FromQuery] Guid[]? categoryIds,
        CancellationToken ct)
    {
        var data = await _ai.GetRecommendationsAsync(CurrentUserId(), categoryIds, ct);
        return Ok(ApiResponse<AiRecommendationResponse>.Ok(data));
    }

    private string? CurrentUserId()
        => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private List<string> ModelErrors()
        => ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}
