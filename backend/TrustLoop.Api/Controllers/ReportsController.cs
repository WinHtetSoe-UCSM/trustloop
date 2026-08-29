using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ReportDto>>> Create([FromBody] CreateReportDto dto)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<ReportDto>.Fail("Unauthorized."));
        }

        var (success, data, message) = await _reports.CreateAsync(dto, userId);
        if (!success || data is null)
        {
            return BadRequest(ApiResponse<ReportDto>.Fail(message));
        }

        return Ok(ApiResponse<ReportDto>.Ok(data, message));
    }

    [HttpGet("mine")]
    public async Task<ActionResult<ApiResponse<PagedResult<ReportDto>>>> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<PagedResult<ReportDto>>.Fail("Unauthorized."));
        }

        var result = await _reports.GetMineAsync(userId, page, pageSize);
        return Ok(ApiResponse<PagedResult<ReportDto>>.Ok(result));
    }

    private string? GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
}
