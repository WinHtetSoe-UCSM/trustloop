using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;

    public CategoryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CategoryDto>> GetAllAsync()
    {
        return await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Icon = c.Icon,
                ProductCount = c.Products.Count(p => p.Status == ProductStatus.Active)
            })
            .ToListAsync();
    }

    public async Task<CategoryDto?> GetByIdAsync(Guid id)
    {
        return await _db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Icon = c.Icon,
                ProductCount = c.Products.Count(p => p.Status == ProductStatus.Active)
            })
            .FirstOrDefaultAsync();
    }
}
