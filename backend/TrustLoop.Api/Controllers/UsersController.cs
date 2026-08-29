using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserProfileService _profiles;
    private readonly IReviewService _reviews;

    public UsersController(IUserProfileService profiles, IReviewService reviews)
    {
        _profiles = profiles;
        _reviews = reviews;
    }

    [HttpGet("{id}/profile")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PublicUserProfileDto>>> GetProfile(string id)
    {
        var profile = await _profiles.GetPublicProfileAsync(id);
        if (profile is null)
        {
            return NotFound(ApiResponse<PublicUserProfileDto>.Fail("User not found."));
        }

        return Ok(ApiResponse<PublicUserProfileDto>.Ok(profile));
    }

    [HttpGet("{id}/reviews")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> GetReviews(
        string id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _reviews.GetForUserAsync(id, page, pageSize);
        return Ok(ApiResponse<PagedResult<ReviewDto>>.Ok(result));
    }

    [HttpGet("{id}/trust-score")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<TrustScoreExplanationDto>>> GetTrustExplanation(
        string id,
        [FromServices] ITrustScoreService trustScore)
    {
        var explanation = await trustScore.GetExplanationAsync(id);
        if (explanation is null)
        {
            return NotFound(ApiResponse<TrustScoreExplanationDto>.Fail("User not found."));
        }

        return Ok(ApiResponse<TrustScoreExplanationDto>.Ok(explanation));
    }
}
