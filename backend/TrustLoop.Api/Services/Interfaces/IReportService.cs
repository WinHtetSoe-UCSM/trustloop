using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Services.Interfaces;

public interface IReportService
{
    Task<(bool Success, ReportDto? Data, string Message)> CreateAsync(CreateReportDto dto, string reporterId);
    Task<PagedResult<ReportDto>> GetMineAsync(string reporterId, int page = 1, int pageSize = 20);
}
