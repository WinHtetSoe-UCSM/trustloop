using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class TransactionService : ITransactionService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;
    private readonly ITrustScoreService _trustScore;

    public TransactionService(
        AppDbContext db,
        INotificationService notifications,
        ITrustScoreService trustScore)
    {
        _db = db;
        _notifications = notifications;
        _trustScore = trustScore;
    }

    public async Task<PagedResult<TransactionDto>> GetMineAsync(string userId, int page = 1, int pageSize = 20)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Transactions.AsNoTracking()
            .Where(t => t.BuyerId == userId || t.SellerId == userId);

        var totalItems = await query.CountAsync();
        var items = await Project(query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize))
            .ToListAsync();

        return new PagedResult<TransactionDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    public async Task<TransactionDto?> GetByIdAsync(Guid id, string userId)
    {
        return await Project(_db.Transactions.AsNoTracking()
                .Where(t => t.Id == id && (t.BuyerId == userId || t.SellerId == userId)))
            .FirstOrDefaultAsync();
    }

    public async Task<(bool Success, TransactionDto? Data, string Message)> ConfirmAsync(Guid id, string userId)
    {
        var transaction = await _db.Transactions
            .Include(t => t.Product)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (transaction is null)
        {
            return (false, null, "Transaction not found.");
        }

        if (transaction.BuyerId != userId && transaction.SellerId != userId)
        {
            return (false, null, "Not allowed.");
        }

        if (transaction.Status != TransactionStatus.Pending)
        {
            return (false, null, "Only pending transactions can be confirmed.");
        }

        transaction.Status = TransactionStatus.Confirmed;
        transaction.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var otherParty = transaction.BuyerId == userId ? transaction.SellerId : transaction.BuyerId;
        await _notifications.CreateAsync(
            otherParty,
            NotificationType.TransactionUpdated,
            "Transaction confirmed",
            $"Transaction for {transaction.Product.Title} was confirmed.",
            transaction.Id.ToString());

        return (true, await GetByIdAsync(id, userId), "Transaction confirmed.");
    }

    public async Task<(bool Success, TransactionDto? Data, string Message)> CompleteAsync(Guid id, string userId)
    {
        var transaction = await _db.Transactions
            .Include(t => t.Product)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (transaction is null)
        {
            return (false, null, "Transaction not found.");
        }

        if (transaction.BuyerId != userId && transaction.SellerId != userId)
        {
            return (false, null, "Not allowed.");
        }

        if (transaction.Status is not (TransactionStatus.Pending or TransactionStatus.Confirmed))
        {
            return (false, null, "Transaction cannot be completed in its current status.");
        }

        var now = DateTime.UtcNow;
        transaction.Status = TransactionStatus.Completed;
        transaction.UpdatedAt = now;
        transaction.CompletedAt = now;
        transaction.Product.Status = ProductStatus.Sold;
        transaction.Product.UpdatedAt = now;
        await _db.SaveChangesAsync();

        var otherParty = transaction.BuyerId == userId ? transaction.SellerId : transaction.BuyerId;
        await _notifications.CreateAsync(
            otherParty,
            NotificationType.TransactionUpdated,
            "Transaction completed",
            $"Transaction for {transaction.Product.Title} was completed.",
            transaction.Id.ToString());

        await _trustScore.CalculateAndUpdateAsync(transaction.BuyerId);
        await _trustScore.CalculateAndUpdateAsync(transaction.SellerId);

        return (true, await GetByIdAsync(id, userId), "Transaction completed.");
    }

    public async Task<(bool Success, TransactionDto? Data, string Message)> CancelAsync(Guid id, string userId)
    {
        var transaction = await _db.Transactions
            .Include(t => t.Product)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (transaction is null)
        {
            return (false, null, "Transaction not found.");
        }

        if (transaction.BuyerId != userId && transaction.SellerId != userId)
        {
            return (false, null, "Not allowed.");
        }

        if (transaction.Status is TransactionStatus.Completed or TransactionStatus.Cancelled)
        {
            return (false, null, "Transaction cannot be cancelled.");
        }

        var now = DateTime.UtcNow;
        transaction.Status = TransactionStatus.Cancelled;
        transaction.UpdatedAt = now;

        if (transaction.Product.Status == ProductStatus.Reserved)
        {
            transaction.Product.Status = ProductStatus.Active;
            transaction.Product.UpdatedAt = now;
        }

        await _db.SaveChangesAsync();

        var otherParty = transaction.BuyerId == userId ? transaction.SellerId : transaction.BuyerId;
        await _notifications.CreateAsync(
            otherParty,
            NotificationType.TransactionUpdated,
            "Transaction cancelled",
            $"Transaction for {transaction.Product.Title} was cancelled.",
            transaction.Id.ToString());

        return (true, await GetByIdAsync(id, userId), "Transaction cancelled.");
    }

    private static IQueryable<TransactionDto> Project(IQueryable<Models.Entities.Transaction> query) =>
        query.Select(t => new TransactionDto
        {
            Id = t.Id,
            ProductId = t.ProductId,
            ProductTitle = t.Product.Title,
            ProductImage = t.Product.Images
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .Select(i => i.ImageUrl)
                .FirstOrDefault(),
            OfferId = t.OfferId,
            BuyerId = t.BuyerId,
            BuyerName = t.Buyer.Name,
            SellerId = t.SellerId,
            SellerName = t.Seller.Name,
            Amount = t.Amount,
            Status = t.Status,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt,
            CompletedAt = t.CompletedAt
        });
}
