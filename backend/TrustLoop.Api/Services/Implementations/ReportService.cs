using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(bool Success, ReportDto? Data, string Message)> CreateAsync(CreateReportDto dto, string reporterId)
    {
        if (dto.ProductId is null && string.IsNullOrWhiteSpace(dto.ReportedUserId))
        {
            return (false, null, "Either ProductId or ReportedUserId is required.");
        }

        if (dto.ProductId.HasValue)
        {
            var productExists = await _db.Products.AnyAsync(p => p.Id == dto.ProductId.Value);
            if (!productExists)
            {
                return (false, null, "Product not found.");
            }
        }

        if (!string.IsNullOrWhiteSpace(dto.ReportedUserId))
        {
            var userExists = await _db.Users.AnyAsync(u => u.Id == dto.ReportedUserId);
            if (!userExists)
            {
                return (false, null, "Reported user not found.");
            }

            if (dto.ReportedUserId == reporterId)
            {
                return (false, null, "You cannot report yourself.");
            }
        }

        var report = new Report
        {
            Id = Guid.NewGuid(),
            ReporterId = reporterId,
            ProductId = dto.ProductId,
            ReportedUserId = dto.ReportedUserId,
            Reason = dto.Reason,
            Description = dto.Description,
            Status = ReportStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.Reports.Add(report);
        await _db.SaveChangesAsync();

        return (true, Map(report), "Report submitted.");
    }

    public async Task<PagedResult<ReportDto>> GetMineAsync(string reporterId, int page = 1, int pageSize = 20)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Reports.AsNoTracking().Where(r => r.ReporterId == reporterId);
        var totalItems = await query.CountAsync();
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReportDto
            {
                Id = r.Id,
                ReporterId = r.ReporterId,
                ProductId = r.ProductId,
                ReportedUserId = r.ReportedUserId,
                Reason = r.Reason,
                Description = r.Description,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                ResolvedAt = r.ResolvedAt
            })
            .ToListAsync();

        return new PagedResult<ReportDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    private static ReportDto Map(Report r) => new()
    {
        Id = r.Id,
        ReporterId = r.ReporterId,
        ProductId = r.ProductId,
        ReportedUserId = r.ReportedUserId,
        Reason = r.Reason,
        Description = r.Description,
        Status = r.Status,
        CreatedAt = r.CreatedAt,
        ResolvedAt = r.ResolvedAt
    };
}
