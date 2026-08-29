using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Models.Entities;

namespace TrustLoop.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<AiUsageLog> AiUsageLogs => Set<AiUsageLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.Name).HasMaxLength(100).IsRequired();
            entity.Property(u => u.ProfileImage).HasMaxLength(500);
            entity.Property(u => u.Bio).HasMaxLength(1000);
            entity.Property(u => u.Location).HasMaxLength(200);
            entity.Property(u => u.TrustScore).HasPrecision(5, 2);
            entity.Property(u => u.SuspendReason).HasMaxLength(500);
            entity.HasIndex(u => u.IsSuspended);
        });

        builder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Slug).HasMaxLength(120).IsRequired();
            entity.Property(c => c.Icon).HasMaxLength(100);
            entity.HasIndex(c => c.Slug).IsUnique();

            entity.HasOne(c => c.ParentCategory)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(c => c.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Title).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Description).HasMaxLength(5000).IsRequired();
            entity.Property(p => p.Price).HasPrecision(18, 2);
            entity.Property(p => p.Brand).HasMaxLength(100);
            entity.Property(p => p.Model).HasMaxLength(100);
            entity.Property(p => p.Location).HasMaxLength(200);
            entity.Property(p => p.TrustScore).HasPrecision(5, 2);
            entity.Property(p => p.AIPriceEstimate).HasPrecision(18, 2);

            entity.HasOne(p => p.Seller)
                .WithMany(u => u.Products)
                .HasForeignKey(p => p.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(p => p.SellerId);
            entity.HasIndex(p => p.CategoryId);
            entity.HasIndex(p => p.Status);
            entity.HasIndex(p => p.Price);
            entity.HasIndex(p => p.CreatedAt);
            entity.HasIndex(p => p.Location);
            entity.HasIndex(p => new { p.Status, p.CreatedAt });
            entity.HasIndex(p => new { p.Status, p.CategoryId, p.Price });
        });

        builder.Entity<ProductImage>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.Property(i => i.ImageUrl).HasMaxLength(500).IsRequired();

            entity.HasOne(i => i.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Favorite>(entity =>
        {
            entity.HasKey(f => f.Id);

            entity.HasOne(f => f.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(f => f.Product)
                .WithMany(p => p.Favorites)
                .HasForeignKey(f => f.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(f => new { f.UserId, f.ProductId }).IsUnique();
            entity.HasIndex(f => f.UserId);
            entity.HasIndex(f => f.ProductId);
        });

        builder.Entity<Offer>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Amount).HasPrecision(18, 2);
            entity.Property(o => o.Message).HasMaxLength(1000);
            entity.Property(o => o.CreatedByUserId).HasMaxLength(450).IsRequired();

            entity.HasOne(o => o.Product)
                .WithMany(p => p.Offers)
                .HasForeignKey(o => o.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Buyer)
                .WithMany(u => u.OffersAsBuyer)
                .HasForeignKey(o => o.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Seller)
                .WithMany(u => u.OffersAsSeller)
                .HasForeignKey(o => o.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.ParentOffer)
                .WithMany(o => o.CounterOffers)
                .HasForeignKey(o => o.ParentOfferId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(o => o.ProductId);
            entity.HasIndex(o => o.BuyerId);
            entity.HasIndex(o => o.SellerId);
            entity.HasIndex(o => o.Status);
        });

        builder.Entity<Conversation>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.HasOne(c => c.Product)
                .WithMany(p => p.Conversations)
                .HasForeignKey(c => c.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Buyer)
                .WithMany(u => u.ConversationsAsBuyer)
                .HasForeignKey(c => c.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Seller)
                .WithMany(u => u.ConversationsAsSeller)
                .HasForeignKey(c => c.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(c => new { c.ProductId, c.BuyerId, c.SellerId }).IsUnique();
        });

        builder.Entity<Message>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.MessageText).HasMaxLength(2000).IsRequired();

            entity.HasOne(m => m.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(m => m.Sender)
                .WithMany(u => u.Messages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(m => m.ConversationId);
            entity.HasIndex(m => m.CreatedAt);
            entity.HasIndex(m => new { m.ConversationId, m.CreatedAt });
        });

        builder.Entity<Transaction>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Amount).HasPrecision(18, 2);

            entity.HasOne(t => t.Product)
                .WithMany(p => p.Transactions)
                .HasForeignKey(t => t.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Offer)
                .WithOne(o => o.Transaction)
                .HasForeignKey<Transaction>(t => t.OfferId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Buyer)
                .WithMany(u => u.TransactionsAsBuyer)
                .HasForeignKey(t => t.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Seller)
                .WithMany(u => u.TransactionsAsSeller)
                .HasForeignKey(t => t.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(t => t.BuyerId);
            entity.HasIndex(t => t.SellerId);
            entity.HasIndex(t => t.ProductId);
            entity.HasIndex(t => t.OfferId).IsUnique();
        });

        builder.Entity<Review>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Comment).HasMaxLength(1000);
            entity.Property(r => r.Rating).IsRequired();

            entity.HasOne(r => r.Reviewer)
                .WithMany(u => u.ReviewsWritten)
                .HasForeignKey(r => r.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.ReviewedUser)
                .WithMany(u => u.ReviewsReceived)
                .HasForeignKey(r => r.ReviewedUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Product)
                .WithMany(p => p.Reviews)
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Transaction)
                .WithMany(t => t.Reviews)
                .HasForeignKey(r => r.TransactionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => new { r.TransactionId, r.ReviewerId }).IsUnique();
            entity.HasIndex(r => r.ReviewedUserId);
            entity.HasIndex(r => r.ProductId);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Title).HasMaxLength(200).IsRequired();
            entity.Property(n => n.Message).HasMaxLength(1000).IsRequired();
            entity.Property(n => n.ReferenceId).HasMaxLength(100);

            entity.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(n => n.UserId);
            entity.HasIndex(n => n.IsRead);
            entity.HasIndex(n => new { n.UserId, n.IsRead });
        });

        builder.Entity<Report>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Description).HasMaxLength(2000);

            entity.HasOne(r => r.Reporter)
                .WithMany(u => u.ReportsFiled)
                .HasForeignKey(r => r.ReporterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Product)
                .WithMany(p => p.Reports)
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.ReportedUser)
                .WithMany(u => u.ReportsAgainst)
                .HasForeignKey(r => r.ReportedUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AiUsageLog>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Feature).HasMaxLength(80).IsRequired();
            entity.Property(a => a.UserId).HasMaxLength(450);
            entity.Property(a => a.ErrorCode).HasMaxLength(80);
            entity.HasIndex(a => a.CreatedAt);
            entity.HasIndex(a => a.Feature);
            entity.HasIndex(a => a.UserId);
        });
    }
}
