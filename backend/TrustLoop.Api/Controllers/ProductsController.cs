using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IProductImageService _imageService;
    private readonly IReviewService _reviewService;
    private readonly IOfferService _offerService;

    public ProductsController(
        IProductService productService,
        IProductImageService imageService,
        IReviewService reviewService,
        IOfferService offerService)
    {
        _productService = productService;
        _imageService = imageService;
        _reviewService = reviewService;
        _offerService = offerService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetProducts([FromQuery] ProductQueryParams query)
    {
        var userId = GetUserId();
        var result = await _productService.GetProductsAsync(query, userId);
        return Ok(ApiResponse<PagedResult<ProductListDto>>.Ok(result));
    }

    [HttpGet("mine")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetMyListings(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<ProductListDto>>.Fail("Unauthorized."));
        }

        var result = await _productService.GetMyListingsAsync(userId, page, pageSize);
        return Ok(ApiResponse<PagedResult<ProductListDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> GetProduct(Guid id)
    {
        var product = await _productService.GetProductByIdAsync(id, GetUserId());
        if (product is null)
        {
            return NotFound(ApiResponse<ProductDetailDto>.Fail("Product not found."));
        }

        return Ok(ApiResponse<ProductDetailDto>.Ok(product));
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> Create([FromBody] CreateProductDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<ProductDetailDto>.Fail("Validation failed.", GetModelErrors()));
        }

        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<ProductDetailDto>.Fail("Unauthorized."));
        }

        var (success, data, message, errors) = await _productService.CreateAsync(dto, userId);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<ProductDetailDto>.Fail(message, errors));
        }

        return CreatedAtAction(nameof(GetProduct), new { id = data.Id }, ApiResponse<ProductDetailDto>.Ok(data, message));
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<ProductDetailDto>>> Update(Guid id, [FromBody] UpdateProductDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<ProductDetailDto>.Fail("Validation failed.", GetModelErrors()));
        }

        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<ProductDetailDto>.Fail("Unauthorized."));
        }

        var (success, data, message, errors) = await _productService.UpdateAsync(id, dto, userId, IsAdmin());
        if (!success || data is null)
        {
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(ApiResponse<ProductDetailDto>.Fail(message));
            }

            if (message.Contains("not allowed", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return BadRequest(ApiResponse<ProductDetailDto>.Fail(message, errors));
        }

        return Ok(ApiResponse<ProductDetailDto>.Ok(data, message));
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var (success, message) = await _productService.DeleteAsync(id, userId, IsAdmin());
        if (!success)
        {
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(ApiResponse<object>.Fail(message));
            }

            if (message.Contains("not allowed", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return BadRequest(ApiResponse<object>.Fail(message));
        }

        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    [HttpPost("{productId:guid}/images")]
    [Authorize]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<ApiResponse<ProductImageDto>>> UploadImage(Guid productId, IFormFile file)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<ProductImageDto>.Fail("Unauthorized."));
        }

        if (file is null)
        {
            return BadRequest(ApiResponse<ProductImageDto>.Fail("File is required."));
        }

        var (success, data, message) = await _imageService.UploadAsync(productId, file, userId, IsAdmin());
        if (!success || data is null)
        {
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(ApiResponse<ProductImageDto>.Fail(message));
            }

            if (message.Contains("not allowed", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return BadRequest(ApiResponse<ProductImageDto>.Fail(message));
        }

        return Ok(ApiResponse<ProductImageDto>.Ok(data, message));
    }

    [HttpDelete("{productId:guid}/images/{imageId:guid}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> DeleteImage(Guid productId, Guid imageId)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var (success, message) = await _imageService.DeleteAsync(productId, imageId, userId, IsAdmin());
        if (!success)
        {
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(ApiResponse<object>.Fail(message));
            }

            if (message.Contains("not allowed", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return BadRequest(ApiResponse<object>.Fail(message));
        }

        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    [HttpGet("{id:guid}/reviews")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<ReviewDto>>>> GetReviews(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _reviewService.GetForProductAsync(id, page, pageSize);
        return Ok(ApiResponse<PagedResult<ReviewDto>>.Ok(result));
    }

    [HttpGet("{id:guid}/offers/history")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<List<OfferDto>>>> GetOfferHistory(Guid id)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<List<OfferDto>>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _offerService.GetHistoryForProductAsync(id, userId);
        if (!success || data is null)
        {
            if (message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(ApiResponse<List<OfferDto>>.Fail(message));
            }

            if (message.Contains("Not allowed", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            return BadRequest(ApiResponse<List<OfferDto>>.Fail(message));
        }

        return Ok(ApiResponse<List<OfferDto>>.Ok(data));
    }

    [HttpPut("{productId:guid}/images/{imageId:guid}/primary")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> SetPrimary(Guid productId, Guid imageId)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Unauthorized."));
        }

        var (success, message) = await _imageService.SetPrimaryAsync(productId, imageId, userId, IsAdmin());
        if (!success)
        {
            return BadRequest(ApiResponse<object>.Fail(message));
        }

        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private bool IsAdmin() => User.IsInRole("Admin");

    private List<string> GetModelErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}
