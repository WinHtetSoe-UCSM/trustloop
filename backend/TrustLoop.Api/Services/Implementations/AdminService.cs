using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Constants;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public interface IAdminService
{
    Task<AdminDashboardDto> GetDashboardAsync();
    Task<PagedResult<AdminUserListItemDto>> SearchUsersAsync(string? search, int page, int pageSize);
    Task<AdminUserDetailDto?> GetUserAsync(string userId);
    Task<(bool Success, string Message)> SuspendUserAsync(string userId, string? reason, string adminId);
    Task<(bool Success, string Message)> UnsuspendUserAsync(string userId, string adminId);
    Task<PagedResult<AdminProductListItemDto>> SearchProductsAsync(string? search, ProductStatus? status, int page, int pageSize);
    Task<(bool Success, string Message)> ModerateProductAsync(Guid productId, ProductStatus status, string? note, string adminId);
    Task<PagedResult<AdminReportListItemDto>> GetReportsAsync(ReportStatus? status, int page, int pageSize);
    Task<(bool Success, AdminReportListItemDto? Data, string Message)> ModerateReportAsync(Guid reportId, ReportStatus status, string? note, string adminId);
    Task<AdminAiUsageSummaryDto> GetAiUsageAsync(int days = 7);
}

public class AdminService : IAdminService
{
    private readonly AppDbContext _db;
    private readonly UserManager<Models.Entities.ApplicationUser> _userManager;
    private readonly INotificationService _notifications;
    private readonly ILogger<AdminService> _logger;

    public AdminService(
        AppDbContext db,
        UserManager<Models.Entities.ApplicationUser> userManager,
        INotificationService notifications,
        ILogger<AdminService> logger)
    {
        _db = db;
        _userManager = userManager;
        _notifications = notifications;
        _logger = logger;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync()
    {
        var since = DateTime.UtcNow.AddHours(-24);

        var pendingReports = await _db.Reports.AsNoTracking()
            .Where(r => r.Status == ReportStatus.Pending || r.Status == ReportStatus.Reviewing)
            .OrderByDescending(r => r.CreatedAt)
            .Take(8)
            .Select(r => new AdminReportListItemDto
            {
                Id = r.Id,
                ReporterId = r.ReporterId,
                ReporterName = r.Reporter.Name,
                ProductId = r.ProductId,
                ProductTitle = r.Product != null ? r.Product.Title : null,
                ReportedUserId = r.ReportedUserId,
                ReportedUserName = r.ReportedUser != null ? r.ReportedUser.Name : null,
                Reason = r.Reason,
                Description = r.Description,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                ResolvedAt = r.ResolvedAt
            })
            .ToListAsync();

        var recentProducts = await _db.Products.AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .Take(5)
            .Select(p => new AdminActivityItemDto
            {
                Type = "Product",
                Summary = $"Listing created: {p.Title}",
                CreatedAt = p.CreatedAt,
                ReferenceId = p.Id.ToString()
            })
            .ToListAsync();

        var recentReports = await _db.Reports.AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .Select(r => new AdminActivityItemDto
            {
                Type = "Report",
                Summary = $"Report filed ({r.Reason})",
                CreatedAt = r.CreatedAt,
                ReferenceId = r.Id.ToString()
            })
            .ToListAsync();

        var recentActivity = recentProducts.Concat(recentReports)
            .OrderByDescending(a => a.CreatedAt)
            .Take(10)
            .ToList();

        return new AdminDashboardDto
        {
            UsersCount = await _db.Users.CountAsync(),
            SuspendedUsersCount = await _db.Users.CountAsync(u => u.IsSuspended),
            ProductsCount = await _db.Products.CountAsync(),
            ActiveProductsCount = await _db.Products.CountAsync(p => p.Status == ProductStatus.Active),
            HiddenProductsCount = await _db.Products.CountAsync(p =>
                p.Status == ProductStatus.Hidden || p.Status == ProductStatus.UnderReview || p.Status == ProductStatus.Removed),
            PendingReportsCount = await _db.Reports.CountAsync(r =>
                r.Status == ReportStatus.Pending || r.Status == ReportStatus.Reviewing),
            TransactionsCount = await _db.Transactions.CountAsync(),
            CompletedTransactionsCount = await _db.Transactions.CountAsync(t => t.Status == TransactionStatus.Completed),
            ReviewsCount = await _db.Reviews.CountAsync(),
            OffersCount = await _db.Offers.CountAsync(),
            PendingOffersCount = await _db.Offers.CountAsync(o =>
                o.Status == OfferStatus.Pending || o.Status == OfferStatus.Countered),
            AiRequestsLast24h = await _db.AiUsageLogs.CountAsync(a => a.CreatedAt >= since),
            AiFailuresLast24h = await _db.AiUsageLogs.CountAsync(a => a.CreatedAt >= since && !a.Success),
            PendingReports = pendingReports,
            RecentActivity = recentActivity
        };
    }

    public async Task<PagedResult<AdminUserListItemDto>> SearchUsersAsync(string? search, int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.Name.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        var total = await query.CountAsync();
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = new List<AdminUserListItemDto>();
        foreach (var u in users)
        {
            items.Add(await MapUserListItemAsync(u));
        }

        return new PagedResult<AdminUserListItemDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize)
        };
    }

    public async Task<AdminUserDetailDto?> GetUserAsync(string userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return null;

        var list = await MapUserListItemAsync(user);
        var listings = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .Where(p => p.SellerId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .Take(8)
            .ToListAsync();

        var reports = await _db.Reports.AsNoTracking()
            .Where(r => r.ReportedUserId == userId || (r.Product != null && r.Product.SellerId == userId))
            .OrderByDescending(r => r.CreatedAt)
            .Take(8)
            .Select(r => new AdminReportListItemDto
            {
                Id = r.Id,
                ReporterId = r.ReporterId,
                ReporterName = r.Reporter.Name,
                ProductId = r.ProductId,
                ProductTitle = r.Product != null ? r.Product.Title : null,
                ReportedUserId = r.ReportedUserId,
                ReportedUserName = r.ReportedUser != null ? r.ReportedUser.Name : null,
                Reason = r.Reason,
                Description = r.Description,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                ResolvedAt = r.ResolvedAt
            })
            .ToListAsync();

        return new AdminUserDetailDto
        {
            Id = list.Id,
            Name = list.Name,
            Email = list.Email,
            TrustScore = list.TrustScore,
            IsVerified = list.IsVerified,
            IsSuspended = list.IsSuspended,
            CreatedAt = list.CreatedAt,
            ListingsCount = list.ListingsCount,
            ReportsAgainstCount = list.ReportsAgainstCount,
            CompletedTransactionsCount = list.CompletedTransactionsCount,
            Roles = list.Roles,
            Location = user.Location,
            Bio = user.Bio,
            SuspendedAt = user.SuspendedAt,
            SuspendReason = user.SuspendReason,
            RecentListings = listings.Select(p => new ProductListDto
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                PrimaryImage = p.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
                Condition = p.Condition,
                Status = p.Status,
                Location = p.Location,
                CategoryName = p.Category.Name,
                SellerName = p.Seller.Name,
                TrustScore = p.Seller.TrustScore,
                CreatedAt = p.CreatedAt
            }).ToList(),
            RecentReports = reports
        };
    }

    public async Task<(bool Success, string Message)> SuspendUserAsync(string userId, string? reason, string adminId)
    {
        if (userId == adminId) return (false, "You cannot suspend your own account.");

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return (false, "User not found.");
        if (await _userManager.IsInRoleAsync(user, RoleNames.Admin))
        {
            return (false, "Cannot suspend an administrator.");
        }

        user.IsSuspended = true;
        user.SuspendedAt = DateTime.UtcNow;
        user.SuspendReason = string.IsNullOrWhiteSpace(reason) ? "Suspended by administrator" : reason.Trim();
        await _userManager.UpdateAsync(user);
        _logger.LogInformation("Admin {AdminId} suspended user {UserId}", adminId, userId);
        return (true, "User suspended.");
    }

    public async Task<(bool Success, string Message)> UnsuspendUserAsync(string userId, string adminId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return (false, "User not found.");

        user.IsSuspended = false;
        user.SuspendedAt = null;
        user.SuspendReason = null;
        await _userManager.UpdateAsync(user);
        _logger.LogInformation("Admin {AdminId} unsuspended user {UserId}", adminId, userId);
        return (true, "User unsuspended.");
    }

    public async Task<PagedResult<AdminProductListItemDto>> SearchProductsAsync(string? search, ProductStatus? status, int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Products.AsNoTracking()
            .Include(p => p.Seller)
            .Include(p => p.Category)
            .AsQueryable();

        if (status.HasValue) query = query.Where(p => p.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Title.ToLower().Contains(term) ||
                p.Seller.Name.ToLower().Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new AdminProductListItemDto
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                Status = p.Status,
                SellerId = p.SellerId,
                SellerName = p.Seller.Name,
                CategoryName = p.Category.Name,
                Location = p.Location,
                CreatedAt = p.CreatedAt,
                ReportCount = p.Reports.Count
            })
            .ToListAsync();

        return new PagedResult<AdminProductListItemDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize)
        };
    }

    public async Task<(bool Success, string Message)> ModerateProductAsync(Guid productId, ProductStatus status, string? note, string adminId)
    {
        var allowed = status is ProductStatus.Active or ProductStatus.Hidden
            or ProductStatus.UnderReview or ProductStatus.Removed;
        if (!allowed)
        {
            return (false, "Invalid moderation status. Use Active, Hidden, UnderReview, or Removed.");
        }

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null) return (false, "Product not found.");

        if (product.Status is ProductStatus.Sold or ProductStatus.Reserved &&
            status is ProductStatus.Removed or ProductStatus.Hidden or ProductStatus.UnderReview)
        {
            // Allow hiding reserved/sold from public browse via Hidden/Removed, but keep Sold/Reserved history when restoring to Active is blocked
        }

        if (product.Status is ProductStatus.Sold && status == ProductStatus.Active)
        {
            return (false, "Cannot restore a sold listing to Active.");
        }

        product.Status = status;
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Admin {AdminId} set product {ProductId} to {Status}. Note={Note}",
            adminId, productId, status, note);
        return (true, $"Product marked as {status}.");
    }

    public async Task<PagedResult<AdminReportListItemDto>> GetReportsAsync(ReportStatus? status, int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Reports.AsNoTracking().AsQueryable();
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new AdminReportListItemDto
            {
                Id = r.Id,
                ReporterId = r.ReporterId,
                ReporterName = r.Reporter.Name,
                ProductId = r.ProductId,
                ProductTitle = r.Product != null ? r.Product.Title : null,
                ReportedUserId = r.ReportedUserId,
                ReportedUserName = r.ReportedUser != null ? r.ReportedUser.Name : null,
                Reason = r.Reason,
                Description = r.Description,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                ResolvedAt = r.ResolvedAt
            })
            .ToListAsync();

        return new PagedResult<AdminReportListItemDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize)
        };
    }

    public async Task<(bool Success, AdminReportListItemDto? Data, string Message)> ModerateReportAsync(
        Guid reportId, ReportStatus status, string? note, string adminId)
    {
        if (status is not (ReportStatus.Reviewing or ReportStatus.Resolved or ReportStatus.Dismissed))
        {
            return (false, null, "Status must be Reviewing, Resolved, or Dismissed.");
        }

        var report = await _db.Reports
            .Include(r => r.Reporter)
            .Include(r => r.Product)
            .Include(r => r.ReportedUser)
            .FirstOrDefaultAsync(r => r.Id == reportId);

        if (report is null) return (false, null, "Report not found.");

        report.Status = status;
        if (status is ReportStatus.Resolved or ReportStatus.Dismissed)
        {
            report.ResolvedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        if (status is ReportStatus.Resolved or ReportStatus.Dismissed)
        {
            await _notifications.CreateAsync(
                report.ReporterId,
                NotificationType.ReportUpdated,
                status == ReportStatus.Resolved ? "Report resolved" : "Report dismissed",
                string.IsNullOrWhiteSpace(note)
                    ? $"Your report was marked as {status}."
                    : $"Your report was marked as {status}: {note.Trim()}",
                report.Id.ToString());
        }

        _logger.LogInformation("Admin {AdminId} set report {ReportId} to {Status}", adminId, reportId, status);

        return (true, new AdminReportListItemDto
        {
            Id = report.Id,
            ReporterId = report.ReporterId,
            ReporterName = report.Reporter.Name,
            ProductId = report.ProductId,
            ProductTitle = report.Product?.Title,
            ReportedUserId = report.ReportedUserId,
            ReportedUserName = report.ReportedUser?.Name,
            Reason = report.Reason,
            Description = report.Description,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            ResolvedAt = report.ResolvedAt
        }, $"Report marked as {status}.");
    }

    public async Task<AdminAiUsageSummaryDto> GetAiUsageAsync(int days = 7)
    {
        days = Math.Clamp(days, 1, 90);
        var since = DateTime.UtcNow.AddDays(-days);
        var logs = await _db.AiUsageLogs.AsNoTracking()
            .Where(a => a.CreatedAt >= since)
            .ToListAsync();

        var byFeature = logs
            .GroupBy(l => l.Feature)
            .Select(g => new AdminAiFeatureStatDto
            {
                Feature = g.Key,
                Count = g.Count(),
                Failures = g.Count(x => !x.Success),
                AverageDurationMs = g.Average(x => x.DurationMs)
            })
            .OrderByDescending(x => x.Count)
            .ToList();

        return new AdminAiUsageSummaryDto
        {
            TotalRequests = logs.Count,
            SuccessCount = logs.Count(l => l.Success),
            FailureCount = logs.Count(l => !l.Success),
            AverageDurationMs = logs.Count == 0 ? 0 : logs.Average(l => l.DurationMs),
            TotalTokens = logs.Where(l => l.TokenUsage.HasValue).Sum(l => l.TokenUsage ?? 0),
            ByFeature = byFeature
        };
    }

    private async Task<AdminUserListItemDto> MapUserListItemAsync(Models.Entities.ApplicationUser u)
    {
        var roles = await _userManager.GetRolesAsync(u);
        return new AdminUserListItemDto
        {
            Id = u.Id,
            Name = u.Name,
            Email = u.Email ?? string.Empty,
            TrustScore = u.TrustScore,
            IsVerified = u.IsVerified,
            IsSuspended = u.IsSuspended,
            CreatedAt = u.CreatedAt,
            ListingsCount = await _db.Products.CountAsync(p => p.SellerId == u.Id),
            ReportsAgainstCount = await _db.Reports.CountAsync(r => r.ReportedUserId == u.Id),
            CompletedTransactionsCount = await _db.Transactions.CountAsync(t =>
                (t.BuyerId == u.Id || t.SellerId == u.Id) && t.Status == TransactionStatus.Completed),
            Roles = roles.ToList()
        };
    }
}
