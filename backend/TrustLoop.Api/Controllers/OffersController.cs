using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/offers")]
public class OffersController : ControllerBase
{
    private readonly IOfferService _offers;

    public OffersController(IOfferService offers)
    {
        _offers = offers;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<OfferDto>>> Create([FromBody] CreateOfferDto dto)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<OfferDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _offers.CreateAsync(dto, userId);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<OfferDto>.Fail(message));
        }

        return Ok(ApiResponse<OfferDto>.Ok(data, message));
    }

    [HttpGet("mine")]
    public async Task<ActionResult<ApiResponse<PagedResult<OfferDto>>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<OfferDto>>.Fail("Unauthorized."));
        }

        var result = await _offers.GetMyAsync(userId, page, pageSize);
        return Ok(ApiResponse<PagedResult<OfferDto>>.Ok(result));
    }

    [HttpGet("received")]
    public async Task<ActionResult<ApiResponse<PagedResult<OfferDto>>>> GetReceived(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<OfferDto>>.Fail("Unauthorized."));
        }

        var result = await _offers.GetReceivedAsync(userId, page, pageSize);
        return Ok(ApiResponse<PagedResult<OfferDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<OfferDto>>> GetById(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<OfferDto>.Fail("Unauthorized."));
        }

        var offer = await _offers.GetByIdAsync(id, userId);
        if (offer is null)
        {
            return NotFound(ApiResponse<OfferDto>.Fail("Offer not found."));
        }

        return Ok(ApiResponse<OfferDto>.Ok(offer));
    }

    [HttpPost("{id:guid}/accept")]
    [HttpPut("{id:guid}/accept")]
    public async Task<ActionResult<ApiResponse<OfferDto>>> Accept(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<OfferDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _offers.AcceptAsync(id, userId);
        if (!success || data is null)
        {
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(ApiResponse<OfferDto>.Fail(message));
            }

            if (message.Contains("not a participant", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return BadRequest(ApiResponse<OfferDto>.Fail(message));
        }

        return Ok(ApiResponse<OfferDto>.Ok(data, message));
    }

    [HttpPost("{id:guid}/reject")]
    [HttpPut("{id:guid}/reject")]
    public async Task<ActionResult<ApiResponse<OfferDto>>> Reject(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<OfferDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _offers.RejectAsync(id, userId);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<OfferDto>.Fail(message));
        }

        return Ok(ApiResponse<OfferDto>.Ok(data, message));
    }

    [HttpPost("{id:guid}/counter")]
    public async Task<ActionResult<ApiResponse<OfferDto>>> Counter(Guid id, [FromBody] CounterOfferDto dto)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<OfferDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _offers.CounterAsync(id, dto, userId);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<OfferDto>.Fail(message));
        }

        return Ok(ApiResponse<OfferDto>.Ok(data, message));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<OfferDto>>> Cancel(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<OfferDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _offers.CancelAsync(id, userId);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<OfferDto>.Fail(message));
        }

        return Ok(ApiResponse<OfferDto>.Ok(data, message));
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
}
