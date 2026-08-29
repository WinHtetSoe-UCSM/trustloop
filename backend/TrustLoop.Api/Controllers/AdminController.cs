using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Constants;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Implementations;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = RoleNames.Admin)]
public class AdminController : ControllerBase
{
    private readonly IAdminService _admin;

    public AdminController(IAdminService admin)
    {
        _admin = admin;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<AdminDashboardDto>>> Dashboard()
        => Ok(ApiResponse<AdminDashboardDto>.Ok(await _admin.GetDashboardAsync()));

    [HttpGet("users")]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminUserListItemDto>>>> Users(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
        => Ok(ApiResponse<PagedResult<AdminUserListItemDto>>.Ok(
            await _admin.SearchUsersAsync(search, page, pageSize)));

    [HttpGet("users/{id}")]
    public async Task<ActionResult<ApiResponse<AdminUserDetailDto>>> UserDetail(string id)
    {
        var user = await _admin.GetUserAsync(id);
        if (user is null) return NotFound(ApiResponse<AdminUserDetailDto>.Fail("User not found."));
        return Ok(ApiResponse<AdminUserDetailDto>.Ok(user));
    }

    [HttpPost("users/{id}/suspend")]
    public async Task<ActionResult<ApiResponse<object>>> Suspend(string id, [FromBody] SuspendUserRequest? request)
    {
        var (ok, message) = await _admin.SuspendUserAsync(id, request?.Reason, AdminId());
        if (!ok) return BadRequest(ApiResponse.FailMessage(message));
        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    [HttpPost("users/{id}/unsuspend")]
    public async Task<ActionResult<ApiResponse<object>>> Unsuspend(string id)
    {
        var (ok, message) = await _admin.UnsuspendUserAsync(id, AdminId());
        if (!ok) return BadRequest(ApiResponse.FailMessage(message));
        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    [HttpGet("products")]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminProductListItemDto>>>> Products(
        [FromQuery] string? search,
        [FromQuery] ProductStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
        => Ok(ApiResponse<PagedResult<AdminProductListItemDto>>.Ok(
            await _admin.SearchProductsAsync(search, status, page, pageSize)));

    [HttpPost("products/{id}/moderate")]
    public async Task<ActionResult<ApiResponse<object>>> ModerateProduct(Guid id, [FromBody] ModerateProductRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse.FailMessage("Invalid request."));
        }

        var (ok, message) = await _admin.ModerateProductAsync(id, request.Status, request.Note, AdminId());
        if (!ok) return BadRequest(ApiResponse.FailMessage(message));
        return Ok(ApiResponse<object>.Ok(new { }, message));
    }

    [HttpGet("reports")]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminReportListItemDto>>>> Reports(
        [FromQuery] ReportStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
        => Ok(ApiResponse<PagedResult<AdminReportListItemDto>>.Ok(
            await _admin.GetReportsAsync(status, page, pageSize)));

    [HttpPost("reports/{id}/moderate")]
    public async Task<ActionResult<ApiResponse<AdminReportListItemDto>>> ModerateReport(
        Guid id, [FromBody] ModerateReportRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<AdminReportListItemDto>.Fail("Invalid request."));
        }

        var (ok, data, message) = await _admin.ModerateReportAsync(id, request.Status, request.ResolutionNote, AdminId());
        if (!ok || data is null) return BadRequest(ApiResponse<AdminReportListItemDto>.Fail(message));
        return Ok(ApiResponse<AdminReportListItemDto>.Ok(data, message));
    }

    [HttpGet("ai-usage")]
    public async Task<ActionResult<ApiResponse<AdminAiUsageSummaryDto>>> AiUsage([FromQuery] int days = 7)
        => Ok(ApiResponse<AdminAiUsageSummaryDto>.Ok(await _admin.GetAiUsageAsync(days)));

    private string AdminId()
        => User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? throw new InvalidOperationException("Missing user id claim.");
}
