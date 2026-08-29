using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class OfferService : IOfferService
{
    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;

    public OfferService(AppDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<(bool Success, OfferDto? Data, string Message)> CreateAsync(CreateOfferDto dto, string buyerId)
    {
        var product = await _db.Products
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == dto.ProductId);

        if (product is null)
        {
            return (false, null, "Product not found.");
        }

        if (product.Status != ProductStatus.Active)
        {
            return (false, null, "Product is not available for offers.");
        }

        if (product.SellerId == buyerId)
        {
            return (false, null, "You cannot make an offer on your own product.");
        }

        var offer = new Offer
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            BuyerId = buyerId,
            SellerId = product.SellerId,
            Amount = dto.Amount,
            Message = dto.Message,
            Status = OfferStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedByUserId = buyerId
        };

        _db.Offers.Add(offer);
        await _db.SaveChangesAsync();

        await _notifications.CreateAsync(
            product.SellerId,
            NotificationType.NewOffer,
            "New offer received",
            $"You received an offer of {dto.Amount:N0} MMK on {product.Title}.",
            offer.Id.ToString());

        var result = await MapOfferAsync(offer.Id);
        return (true, result, "Offer created.");
    }

    public async Task<PagedResult<OfferDto>> GetMyAsync(string buyerId, int page = 1, int pageSize = 20)
    {
        return await QueryOffersAsync(o => o.BuyerId == buyerId, page, pageSize);
    }

    public async Task<PagedResult<OfferDto>> GetReceivedAsync(string sellerId, int page = 1, int pageSize = 20)
    {
        return await QueryOffersAsync(o => o.SellerId == sellerId, page, pageSize);
    }

    public async Task<OfferDto?> GetByIdAsync(Guid id, string userId)
    {
        var offer = await _db.Offers.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id && (o.BuyerId == userId || o.SellerId == userId));

        return offer is null ? null : await MapOfferAsync(id);
    }

    public async Task<(bool Success, OfferDto? Data, string Message)> AcceptAsync(Guid id, string userId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();

        try
        {
            var offer = await _db.Offers.FirstOrDefaultAsync(o => o.Id == id);
            if (offer is null)
            {
                return (false, null, "Offer not found.");
            }

            if (userId != offer.BuyerId && userId != offer.SellerId)
            {
                return (false, null, "You are not a participant in this offer.");
            }

            var creatorId = string.IsNullOrEmpty(offer.CreatedByUserId)
                ? (offer.ParentOfferId == null ? offer.BuyerId : offer.SellerId)
                : offer.CreatedByUserId;

            if (userId == creatorId)
            {
                return (false, null, "You cannot accept your own offer. Wait for the other party.");
            }

            if (offer.Status is not (OfferStatus.Pending or OfferStatus.Countered))
            {
                return (false, null, "Offer cannot be accepted in its current status.");
            }

            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == offer.ProductId);
            if (product is null)
            {
                return (false, null, "Product not found.");
            }

            if (product.Status != ProductStatus.Active)
            {
                return (false, null, "Product is not active.");
            }

            // Atomic claim: only one accept can flip Active → Reserved
            var now = DateTime.UtcNow;
            var claimed = await _db.Products
                .Where(p => p.Id == offer.ProductId && p.Status == ProductStatus.Active)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Status, ProductStatus.Reserved)
                    .SetProperty(p => p.UpdatedAt, now));

            if (claimed == 0)
            {
                await tx.RollbackAsync();
                return (false, null, "Product was just reserved by another accepted offer.");
            }

            // Refresh tracked entity after ExecuteUpdate
            await _db.Entry(product).ReloadAsync();

            offer.Status = OfferStatus.Accepted;
            offer.UpdatedAt = now;

            var otherOffers = await _db.Offers
                .Where(o => o.ProductId == offer.ProductId &&
                            o.Id != offer.Id &&
                            (o.Status == OfferStatus.Pending || o.Status == OfferStatus.Countered))
                .ToListAsync();

            foreach (var other in otherOffers)
            {
                other.Status = OfferStatus.Rejected;
                other.UpdatedAt = now;
            }

            var existingTx = await _db.Transactions.AnyAsync(t => t.OfferId == offer.Id);
            if (existingTx)
            {
                await tx.RollbackAsync();
                return (false, null, "A transaction already exists for this offer.");
            }

            var transaction = new Transaction
            {
                Id = Guid.NewGuid(),
                ProductId = offer.ProductId,
                OfferId = offer.Id,
                BuyerId = offer.BuyerId,
                SellerId = offer.SellerId,
                Amount = offer.Amount,
                Status = TransactionStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.Transactions.Add(transaction);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var otherPartyId = userId == offer.BuyerId ? offer.SellerId : offer.BuyerId;

            await _notifications.CreateAsync(
                otherPartyId,
                NotificationType.OfferAccepted,
                "Offer accepted",
                $"An offer of {offer.Amount:N0} MMK was accepted.",
                offer.Id.ToString());

            await _notifications.CreateAsync(
                offer.BuyerId,
                NotificationType.TransactionUpdated,
                "Transaction created",
                "A pending transaction was created for your accepted offer.",
                transaction.Id.ToString());

            await _notifications.CreateAsync(
                offer.SellerId,
                NotificationType.TransactionUpdated,
                "Transaction created",
                "A pending transaction was created for an accepted offer.",
                transaction.Id.ToString());

            foreach (var other in otherOffers)
            {
                var notifyId = string.IsNullOrEmpty(other.CreatedByUserId) ? other.BuyerId : other.CreatedByUserId;
                await _notifications.CreateAsync(
                    notifyId,
                    NotificationType.OfferRejected,
                    "Offer rejected",
                    "Another offer was accepted for this product.",
                    other.Id.ToString());
            }

            var result = await MapOfferAsync(offer.Id);
            return (true, result, "Offer accepted.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Success, OfferDto? Data, string Message)> RejectAsync(Guid id, string userId)
    {
        var offer = await _db.Offers.FirstOrDefaultAsync(o => o.Id == id);
        if (offer is null)
        {
            return (false, null, "Offer not found.");
        }

        if (userId != offer.BuyerId && userId != offer.SellerId)
        {
            return (false, null, "You are not a participant in this offer.");
        }

        if (!string.IsNullOrEmpty(offer.CreatedByUserId) && userId == offer.CreatedByUserId)
        {
            return (false, null, "You cannot reject your own offer. Cancel it instead.");
        }

        if (string.IsNullOrEmpty(offer.CreatedByUserId) && offer.ParentOfferId == null && userId != offer.SellerId)
        {
            return (false, null, "Only the seller can reject this offer.");
        }

        if (string.IsNullOrEmpty(offer.CreatedByUserId) && offer.ParentOfferId != null && userId != offer.BuyerId)
        {
            return (false, null, "Only the buyer can reject this counter offer.");
        }

        if (offer.Status is not (OfferStatus.Pending or OfferStatus.Countered))
        {
            return (false, null, "Offer cannot be rejected in its current status.");
        }

        offer.Status = OfferStatus.Rejected;
        offer.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var notifyId = string.IsNullOrEmpty(offer.CreatedByUserId) ? offer.BuyerId : offer.CreatedByUserId;
        await _notifications.CreateAsync(
            notifyId,
            NotificationType.OfferRejected,
            "Offer rejected",
            "Your offer was rejected.",
            offer.Id.ToString());

        return (true, await MapOfferAsync(offer.Id), "Offer rejected.");
    }

    public async Task<(bool Success, OfferDto? Data, string Message)> CounterAsync(Guid id, CounterOfferDto dto, string userId)
    {
        var original = await _db.Offers
            .Include(o => o.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (original is null)
        {
            return (false, null, "Offer not found.");
        }

        if (userId != original.BuyerId && userId != original.SellerId)
        {
            return (false, null, "You are not a participant in this offer.");
        }

        var originalCreator = string.IsNullOrEmpty(original.CreatedByUserId)
            ? (original.ParentOfferId == null ? original.BuyerId : original.SellerId)
            : original.CreatedByUserId;

        if (userId == originalCreator)
        {
            return (false, null, "Wait for the other party before sending another counter.");
        }

        if (original.Status is not (OfferStatus.Pending or OfferStatus.Countered))
        {
            return (false, null, "Offer cannot be countered in its current status.");
        }

        if (original.Product.Status != ProductStatus.Active)
        {
            return (false, null, "Product is not available for offers.");
        }

        var now = DateTime.UtcNow;
        original.Status = OfferStatus.Countered;
        original.UpdatedAt = now;

        var counter = new Offer
        {
            Id = Guid.NewGuid(),
            ProductId = original.ProductId,
            BuyerId = original.BuyerId,
            SellerId = original.SellerId,
            Amount = dto.Amount,
            Message = dto.Message,
            Status = OfferStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now,
            ExpiresAt = now.AddDays(7),
            ParentOfferId = original.Id,
            CreatedByUserId = userId
        };

        _db.Offers.Add(counter);
        await _db.SaveChangesAsync();

        var notifyUserId = userId == original.BuyerId ? original.SellerId : original.BuyerId;
        await _notifications.CreateAsync(
            notifyUserId,
            NotificationType.CounterOffer,
            "Counter offer received",
            $"A counter offer of {dto.Amount:N0} MMK was received.",
            counter.Id.ToString());

        return (true, await MapOfferAsync(counter.Id), "Counter offer created.");
    }

    public async Task<(bool Success, OfferDto? Data, string Message)> CancelAsync(Guid id, string buyerId)
    {
        var offer = await _db.Offers.FirstOrDefaultAsync(o => o.Id == id);
        if (offer is null)
        {
            return (false, null, "Offer not found.");
        }

        if (offer.CreatedByUserId != buyerId && offer.BuyerId != buyerId)
        {
            return (false, null, "You can only cancel offers you created.");
        }

        if (offer.Status is not (OfferStatus.Pending or OfferStatus.Countered))
        {
            return (false, null, "Only pending or countered offers can be cancelled.");
        }

        offer.Status = OfferStatus.Cancelled;
        offer.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return (true, await MapOfferAsync(offer.Id), "Offer cancelled.");
    }

    public async Task<(bool Success, List<OfferDto>? Data, string Message)> GetHistoryForProductAsync(Guid productId, string userId)
    {
        var product = await _db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
        {
            return (false, null, "Product not found.");
        }

        var isParticipant = product.SellerId == userId ||
            await _db.Offers.AnyAsync(o => o.ProductId == productId && o.BuyerId == userId);

        if (!isParticipant)
        {
            return (false, null, "Not allowed to view offer history.");
        }

        var offers = await _db.Offers.AsNoTracking()
            .Where(o => o.ProductId == productId && (o.BuyerId == userId || o.SellerId == userId || product.SellerId == userId))
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => o.Id)
            .ToListAsync();

        var mapped = new List<OfferDto>();
        foreach (var offerId in offers)
        {
            var dto = await MapOfferAsync(offerId);
            if (dto is not null)
            {
                mapped.Add(dto);
            }
        }

        return (true, mapped, "OK");
    }

    private async Task<PagedResult<OfferDto>> QueryOffersAsync(
        System.Linq.Expressions.Expression<Func<Offer, bool>> predicate,
        int page,
        int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 20 : pageSize;

        var query = _db.Offers.AsNoTracking().Where(predicate);
        var totalItems = await query.CountAsync();
        var ids = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => o.Id)
            .ToListAsync();

        var items = new List<OfferDto>();
        foreach (var id in ids)
        {
            var dto = await MapOfferAsync(id);
            if (dto is not null)
            {
                items.Add(dto);
            }
        }

        return new PagedResult<OfferDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    private async Task<OfferDto?> MapOfferAsync(Guid id)
    {
        return await _db.Offers.AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new OfferDto
            {
                Id = o.Id,
                ProductId = o.ProductId,
                ProductTitle = o.Product.Title,
                ProductImage = o.Product.Images
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.DisplayOrder)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(),
                BuyerId = o.BuyerId,
                BuyerName = o.Buyer.Name,
                SellerId = o.SellerId,
                SellerName = o.Seller.Name,
                Amount = o.Amount,
                Message = o.Message,
                Status = o.Status,
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt,
                ExpiresAt = o.ExpiresAt,
                ParentOfferId = o.ParentOfferId
            })
            .FirstOrDefaultAsync();
    }
}
