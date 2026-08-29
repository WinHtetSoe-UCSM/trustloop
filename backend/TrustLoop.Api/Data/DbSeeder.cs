using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Constants;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;

namespace TrustLoop.Api.Data;

public static class DbSeeder
{
    private static readonly string[] Locations =
        ["Yangon", "Mandalay", "Naypyidaw", "Mawlamyine", "Taunggyi", "Bago"];

    public static async Task SeedAsync(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        await SeedRolesAsync(roleManager);
        await SeedAdminAsync(userManager);
        await SeedCategoriesAsync(context);
        await SeedDemoProductsAsync(context, userManager);
        await SeedInteractionsAsync(context, userManager);
        await EnsureDemoRolesAsync(userManager);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { RoleNames.Admin, RoleNames.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager)
    {
        var admin = await userManager.FindByEmailAsync("admin@trustloop.mm");
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = "admin@trustloop.mm",
                Email = "admin@trustloop.mm",
                Name = "TrustLoop Admin",
                Location = "Yangon",
                CreatedAt = DateTime.UtcNow,
                IsVerified = true,
                TrustScore = 100,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, "Password1");
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to create demo admin: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, RoleNames.Admin))
        {
            await userManager.AddToRoleAsync(admin, RoleNames.Admin);
        }

        if (!await userManager.IsInRoleAsync(admin, RoleNames.User))
        {
            await userManager.AddToRoleAsync(admin, RoleNames.User);
        }
    }

    private static async Task EnsureDemoRolesAsync(UserManager<ApplicationUser> userManager)
    {
        foreach (var email in new[] { "demo@trustloop.mm", "demo.buyer@trustloop.mm" })
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null) continue;
            if (!await userManager.IsInRoleAsync(user, RoleNames.User))
            {
                await userManager.AddToRoleAsync(user, RoleNames.User);
            }
        }
    }

    private static async Task SeedCategoriesAsync(AppDbContext context)
    {
        if (await context.Categories.AnyAsync())
        {
            return;
        }

        var categories = new List<Category>
        {
            CreateCategory("Electronics", "electronics", "cpu"),
            CreateCategory("Phones", "phones", "smartphone"),
            CreateCategory("Laptops", "laptops", "laptop"),
            CreateCategory("Furniture", "furniture", "sofa"),
            CreateCategory("Fashion", "fashion", "shirt"),
            CreateCategory("Vehicles", "vehicles", "car"),
            CreateCategory("Home Appliances", "home-appliances", "appliance"),
            CreateCategory("Gaming", "gaming", "gamepad"),
            CreateCategory("Books", "books", "book"),
            CreateCategory("Sports", "sports", "dumbbell"),
            CreateCategory("Other", "other", "box")
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();
    }

    private static async Task SeedDemoProductsAsync(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        if (await context.Products.AnyAsync())
        {
            return;
        }

        var seller = await userManager.FindByEmailAsync("demo@trustloop.mm");
        if (seller is null)
        {
            seller = new ApplicationUser
            {
                UserName = "demo@trustloop.mm",
                Email = "demo@trustloop.mm",
                Name = "TrustLoop Demo Seller",
                Location = "Yangon",
                CreatedAt = DateTime.UtcNow,
                IsVerified = true,
                TrustScore = 92,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(seller, "Password1");
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to create demo seller: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        var categories = await context.Categories.ToListAsync();
        if (categories.Count == 0)
        {
            return;
        }

        Category Cat(string slug) => categories.First(c => c.Slug == slug);

        var catalog = new List<(string Title, string Brand, string Model, decimal Price, ProductCondition Condition, string Category, string Description)>
        {
            ("iPhone 13 128GB", "Apple", "iPhone 13", 1050000, ProductCondition.Good, "phones", "Clean unit with original box. Battery health 87%. Used carefully in Yangon."),
            ("Samsung Galaxy S23", "Samsung", "S23", 1200000, ProductCondition.LikeNew, "phones", "Almost new Galaxy S23, dual SIM, no scratches."),
            ("Xiaomi Redmi Note 12", "Xiaomi", "Note 12", 320000, ProductCondition.Good, "phones", "Reliable daily phone with charger included."),
            ("iPhone 11 64GB", "Apple", "iPhone 11", 650000, ProductCondition.Fair, "phones", "Face ID works. Minor scuffs on frame."),
            ("OPPO A78", "OPPO", "A78", 280000, ProductCondition.Good, "phones", "Smooth performance, good camera for the price."),
            ("Vivo Y36", "Vivo", "Y36", 310000, ProductCondition.LikeNew, "phones", "Lightly used, full accessories."),
            ("Dell Latitude 5400", "Dell", "Latitude 5400", 780000, ProductCondition.Good, "laptops", "i5, 16GB RAM, 256GB SSD. Great for office work."),
            ("Lenovo ThinkPad T480", "Lenovo", "T480", 850000, ProductCondition.Good, "laptops", "Business laptop in solid condition. Keyboard backlight works."),
            ("MacBook Air M1 256GB", "Apple", "MBA M1", 1450000, ProductCondition.LikeNew, "laptops", "Excellent battery, barely used."),
            ("HP Pavilion 15", "HP", "Pavilion 15", 690000, ProductCondition.Good, "laptops", "Ryzen 5, 8GB RAM, suitable for students."),
            ("ASUS VivoBook 14", "ASUS", "VivoBook 14", 620000, ProductCondition.Fair, "laptops", "Some wear on palm rest, fully functional."),
            ("Acer Aspire 5", "Acer", "Aspire 5", 580000, ProductCondition.Good, "laptops", "Everyday laptop with SSD upgrade."),
            ("Gaming Monitor 27 inch 144Hz", "LG", "27GL", 420000, ProductCondition.Good, "electronics", "IPS panel, HDMI + DP cables included."),
            ("Mechanical Keyboard RGB", "Keychron", "K2", 145000, ProductCondition.LikeNew, "electronics", "Wireless mechanical keyboard, brown switches."),
            ("Canon EOS 200D Camera", "Canon", "EOS 200D", 520000, ProductCondition.Good, "electronics", "With 18-55 kit lens. Shutter count low."),
            ("Sony WH-1000XM4", "Sony", "WH-1000XM4", 380000, ProductCondition.Good, "electronics", "Noise cancelling headphones, pads replaced."),
            ("Anker Power Bank 20000mAh", "Anker", "PowerCore", 65000, ProductCondition.New, "electronics", "Sealed unit, fast charge support."),
            ("Logitech MX Master 3", "Logitech", "MX Master 3", 120000, ProductCondition.LikeNew, "electronics", "Ergonomic mouse for productivity."),
            ("Office Chair Ergonomic", "Local", "Mesh Pro", 185000, ProductCondition.Good, "furniture", "Adjustable lumbar support, used 6 months."),
            ("Study Desk 120cm", "Local", "Oak Desk", 150000, ProductCondition.Good, "furniture", "Solid wood study desk, Yangon pickup."),
            ("Sofa 3-Seater Grey", "Local", "Fabric Sofa", 450000, ProductCondition.Fair, "furniture", "Comfortable living room sofa, minor fabric wear."),
            ("Bookshelf 5-Tier", "IKEA-style", "Billy", 95000, ProductCondition.Good, "furniture", "Easy to assemble, white finish."),
            ("Dining Table Set 4 Chairs", "Local", "Teak", 380000, ProductCondition.Good, "furniture", "Teak dining set, Mandalay."),
            ("Wardrobe 2-Door", "Local", "Wardrobe", 260000, ProductCondition.Fair, "furniture", "Spacious wardrobe with mirror."),
            ("Uniqlo Jacket M", "Uniqlo", "Blocktech", 45000, ProductCondition.LikeNew, "fashion", "Waterproof jacket, size M."),
            ("Nike Air Force 1 Size 42", "Nike", "AF1", 110000, ProductCondition.Good, "fashion", "White sneakers, lightly used."),
            ("Levi's 511 Jeans 32", "Levi's", "511", 55000, ProductCondition.Good, "fashion", "Slim fit jeans in dark blue."),
            ("H&M Summer Dress S", "H&M", "Dress", 28000, ProductCondition.LikeNew, "fashion", "Floral dress, worn twice."),
            ("Adidas Cap", "Adidas", "Dad Cap", 18000, ProductCondition.New, "fashion", "Brand new with tags."),
            ("Honda Wave 125", "Honda", "Wave 125", 1850000, ProductCondition.Good, "vehicles", "2020 model, service history available."),
            ("Yamaha Mio Gear", "Yamaha", "Mio", 2100000, ProductCondition.LikeNew, "vehicles", "Low mileage scooter, Naypyidaw."),
            ("Electric Bicycle", "Local", "E-Bike", 650000, ProductCondition.Good, "vehicles", "Battery range about 40km."),
            ("Car Roof Box", "Thule-style", "RoofBox", 220000, ProductCondition.Fair, "vehicles", "Fits most sedans, brackets included."),
            ("Samsung Twin Tub Washer", "Samsung", "Twin Tub", 180000, ProductCondition.Good, "home-appliances", "7kg capacity, works perfectly."),
            ("Panasonic Microwave", "Panasonic", "NN-ST", 95000, ProductCondition.Good, "home-appliances", "25L microwave, Bago."),
            ("Philips Air Fryer", "Philips", "HD9200", 145000, ProductCondition.LikeNew, "home-appliances", "Barely used, with recipe booklet."),
            ("Haier Refrigerator 2-Door", "Haier", "HRF", 420000, ProductCondition.Good, "home-appliances", "Energy efficient, frost free."),
            ("Rice Cooker 1.8L", "Sharp", "KS", 45000, ProductCondition.Fair, "home-appliances", "Reliable cooker for family use."),
            ("PlayStation 5 Disc", "Sony", "PS5", 1650000, ProductCondition.LikeNew, "gaming", "Disc edition with 1 controller."),
            ("Nintendo Switch OLED", "Nintendo", "Switch OLED", 780000, ProductCondition.Good, "gaming", "With dock and Mario Kart."),
            ("Xbox Series S", "Microsoft", "Series S", 720000, ProductCondition.Good, "gaming", "Digital console, 512GB."),
            ("Gaming Chair Black/Red", "Local", "GC-01", 195000, ProductCondition.Good, "gaming", "Reclining gaming chair."),
            ("DualSense Controller", "Sony", "DualSense", 120000, ProductCondition.New, "gaming", "Sealed PS5 controller."),
            ("IELTS Cambridge Books Set", "Cambridge", "IELTS 15-18", 65000, ProductCondition.Good, "books", "Complete practice set with CDs."),
            ("Atomic Habits Myanmar Edition", "Local Press", "Atomic Habits", 12000, ProductCondition.LikeNew, "books", "Self-improvement bestseller."),
            ("Programming in C# Textbook", "O'Reilly", "C#", 35000, ProductCondition.Fair, "books", "Used by CS student, notes inside."),
            ("Kids Story Books Bundle", "Local", "Bundle", 18000, ProductCondition.Good, "books", "10 illustrated story books."),
            ("Dumbbell Set 20kg", "Local", "Cast Iron", 85000, ProductCondition.Good, "sports", "Adjustable dumbbells with clips."),
            ("Yoga Mat Premium", "Liforme-style", "Mat", 35000, ProductCondition.LikeNew, "sports", "Non-slip yoga mat."),
            ("Football Size 5", "Adidas", "Tango", 28000, ProductCondition.Good, "sports", "Match ball, Taunggyi."),
            ("Mountain Bike 26 inch", "Giant-style", "MTB", 320000, ProductCondition.Good, "sports", "Front suspension, Mawlamyine pickup."),
            ("Badminton Racket Pair", "Yonex", "NR", 75000, ProductCondition.Good, "sports", "Two rackets with cover."),
            ("Portable Blender", "Local", "USB Blend", 25000, ProductCondition.New, "other", "USB rechargeable blender bottle."),
            ("Camping Tent 2-Person", "Naturehike", "CloudUp", 110000, ProductCondition.Good, "other", "Lightweight tent with groundsheet."),
            ("Tool Kit 108pcs", "Bosch-style", "Toolkit", 68000, ProductCondition.Good, "other", "Home repair toolkit in case.")
        };

        var rng = new Random(42);
        var products = new List<Product>();
        var images = new List<ProductImage>();

        for (var i = 0; i < catalog.Count; i++)
        {
            var item = catalog[i];
            var productId = Guid.NewGuid();
            var location = Locations[i % Locations.Length];
            var created = DateTime.UtcNow.AddDays(-rng.Next(1, 90));

            products.Add(new Product
            {
                Id = productId,
                SellerId = seller.Id,
                CategoryId = Cat(item.Category).Id,
                Title = item.Title,
                Description = item.Description,
                Price = item.Price,
                Condition = item.Condition,
                Brand = item.Brand,
                Model = item.Model,
                Location = location,
                Status = ProductStatus.Active,
                CreatedAt = created,
                UpdatedAt = created,
                ViewCount = rng.Next(5, 400),
                TrustScore = seller.TrustScore
            });

            // Category-themed Unsplash demos (deterministic per index)
            var slug = item.Category;
            var photoPools = new Dictionary<string, string[]>
            {
                ["phones"] = ["https://images.unsplash.com/photo-1511707171634-5f897ff02aa9?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1592899677977-9c10ca588bbd?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1510557880182-3d4d3cba35a5?auto=format&fit=crop&w=800&h=600&q=80"],
                ["laptops"] = ["https://images.unsplash.com/photo-1496181133206-80ce9b88a853?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1517336714731-489689fd1ca8?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1525547719571-a2d4ac8945e2?auto=format&fit=crop&w=800&h=600&q=80"],
                ["electronics"] = ["https://images.unsplash.com/photo-1550009158-9ebf69173e03?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1526170375885-4d8ecf77b99f?auto=format&fit=crop&w=800&h=600&q=80"],
                ["furniture"] = ["https://images.unsplash.com/photo-1555041469-a586c61ea9bc?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1493663284031-b7e3aefcae8b?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1586023492125-27b2c045efd7?auto=format&fit=crop&w=800&h=600&q=80"],
                ["fashion"] = ["https://images.unsplash.com/photo-1445205170230-053b83016050?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1542291026-7eec264c27ff?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1523381210434-271e8be1f52b?auto=format&fit=crop&w=800&h=600&q=80"],
                ["vehicles"] = ["https://images.unsplash.com/photo-1558981806-ec527fa84c39?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1558618666-fcd25c85cd64?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1449965408869-eaa3f722e40d?auto=format&fit=crop&w=800&h=600&q=80"],
                ["home-appliances"] = ["https://images.unsplash.com/photo-1584622650111-993a426fbf0a?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1574269909862-7e1d70bb8078?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1556910103-1c02745aae4d?auto=format&fit=crop&w=800&h=600&q=80"],
                ["gaming"] = ["https://images.unsplash.com/photo-1606144042614-b2417e99c4e3?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1612287230202-1ff1d85d1bdf?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1593305841991-05c297ba4575?auto=format&fit=crop&w=800&h=600&q=80"],
                ["books"] = ["https://images.unsplash.com/photo-1512820532068-a0ac361f3f08?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1495446815901-a7297e633e8d?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1481627834876-b7833e8f5570?auto=format&fit=crop&w=800&h=600&q=80"],
                ["sports"] = ["https://images.unsplash.com/photo-1517836357463-d25dfeac3438?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1461896836934-ffe607ba6851?auto=format&fit=crop&w=800&h=600&q=80"],
                ["other"] = ["https://images.unsplash.com/photo-1523275335684-37898b6baf30?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1560343090-f0409e92791a?auto=format&fit=crop&w=800&h=600&q=80", "https://images.unsplash.com/photo-1526170375885-4d8ecf77b99f?auto=format&fit=crop&w=800&h=600&q=80"]
            };
            var pool = photoPools.TryGetValue(slug, out var urls) ? urls : photoPools["other"];
            var primaryUrl = pool[i % pool.Length];

            images.Add(new ProductImage
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                ImageUrl = primaryUrl,
                IsPrimary = true,
                DisplayOrder = 0
            });

            if (i % 3 == 0)
            {
                images.Add(new ProductImage
                {
                    Id = Guid.NewGuid(),
                    ProductId = productId,
                    ImageUrl = pool[(i + 1) % pool.Length],
                    IsPrimary = false,
                    DisplayOrder = 1
                });
            }
        }

        context.Products.AddRange(products);
        context.ProductImages.AddRange(images);
        await context.SaveChangesAsync();
    }

    private static async Task SeedInteractionsAsync(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        if (await context.Offers.AnyAsync())
        {
            return;
        }

        var seller = await userManager.FindByEmailAsync("demo@trustloop.mm");
        if (seller is null)
        {
            return;
        }

        var buyer = await userManager.FindByEmailAsync("demo.buyer@trustloop.mm");
        if (buyer is null)
        {
            buyer = new ApplicationUser
            {
                UserName = "demo.buyer@trustloop.mm",
                Email = "demo.buyer@trustloop.mm",
                Name = "TrustLoop Demo Buyer",
                Location = "Mandalay",
                CreatedAt = DateTime.UtcNow.AddMonths(-4),
                IsVerified = true,
                TrustScore = 55,
                EmailConfirmed = true,
                Bio = "Looking for good deals on electronics and furniture."
            };

            var result = await userManager.CreateAsync(buyer, "Password1");
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to create demo buyer: " + string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        var products = await context.Products
            .Where(p => p.SellerId == seller.Id)
            .OrderBy(p => p.Title)
            .ToListAsync();

        if (products.Count < 12)
        {
            return;
        }

        var thinkPad = products.FirstOrDefault(p => p.Title.Contains("ThinkPad", StringComparison.OrdinalIgnoreCase))
            ?? products[0];

        var now = DateTime.UtcNow;
        var offers = new List<Offer>();
        var conversations = new List<Conversation>();
        var messages = new List<Message>();
        var transactions = new List<Transaction>();
        var reviews = new List<Review>();
        var notifications = new List<Notification>();

        // ThinkPad negotiation: 600k offer → counter 650k
        var thinkPadOffer = new Offer
        {
            Id = Guid.NewGuid(),
            ProductId = thinkPad.Id,
            BuyerId = buyer.Id,
            SellerId = seller.Id,
            Amount = 600000,
            Message = "Would you take 600,000 for the ThinkPad?",
            Status = OfferStatus.Countered,
            CreatedAt = now.AddDays(-5),
            UpdatedAt = now.AddDays(-4),
            ExpiresAt = now.AddDays(2),
            CreatedByUserId = buyer.Id
        };
        var thinkPadCounter = new Offer
        {
            Id = Guid.NewGuid(),
            ProductId = thinkPad.Id,
            BuyerId = buyer.Id,
            SellerId = seller.Id,
            Amount = 650000,
            Message = "Lowest I can do is 650,000.",
            Status = OfferStatus.Pending,
            CreatedAt = now.AddDays(-4),
            UpdatedAt = now.AddDays(-4),
            ExpiresAt = now.AddDays(3),
            ParentOfferId = thinkPadOffer.Id,
            CreatedByUserId = seller.Id
        };
        offers.Add(thinkPadOffer);
        offers.Add(thinkPadCounter);

        // Additional offers with mixed statuses
        var offerProducts = products.Where(p => p.Id != thinkPad.Id).Take(14).ToList();
        var statuses = new[]
        {
            OfferStatus.Pending, OfferStatus.Pending, OfferStatus.Rejected,
            OfferStatus.Cancelled, OfferStatus.Expired, OfferStatus.Accepted,
            OfferStatus.Accepted, OfferStatus.Accepted, OfferStatus.Accepted,
            OfferStatus.Accepted, OfferStatus.Pending, OfferStatus.Rejected,
            OfferStatus.Cancelled, OfferStatus.Pending
        };

        for (var i = 0; i < offerProducts.Count; i++)
        {
            var product = offerProducts[i];
            var status = statuses[i % statuses.Length];
            var amount = Math.Round(product.Price * (0.85m + (i % 5) * 0.02m), 0);
            offers.Add(new Offer
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                BuyerId = buyer.Id,
                SellerId = seller.Id,
                Amount = amount,
                Message = $"Offer for {product.Title}",
                Status = status,
                CreatedAt = now.AddDays(-(i + 1)),
                UpdatedAt = now.AddDays(-(i + 1)),
                ExpiresAt = status == OfferStatus.Expired ? now.AddDays(-1) : now.AddDays(7 - i),
                CreatedByUserId = buyer.Id
            });
        }

        // Conversations + messages (≥10 conversations, ≥30 messages)
        var conversationProducts = products.Take(10).ToList();
        for (var i = 0; i < conversationProducts.Count; i++)
        {
            var product = conversationProducts[i];
            var conversationId = Guid.NewGuid();
            var created = now.AddDays(-(10 - i));
            conversations.Add(new Conversation
            {
                Id = conversationId,
                ProductId = product.Id,
                BuyerId = buyer.Id,
                SellerId = seller.Id,
                CreatedAt = created,
                LastMessageAt = created.AddHours(3)
            });

            var thread = new[]
            {
                (buyer.Id, $"Hi, is {product.Title} still available?"),
                (seller.Id, "Yes, it is available. Would you like to see more photos?"),
                (buyer.Id, "Yes please. Also open to a fair offer."),
                (seller.Id, "Sure — happy to negotiate within reason.")
            };

            for (var m = 0; m < thread.Length; m++)
            {
                messages.Add(new Message
                {
                    Id = Guid.NewGuid(),
                    ConversationId = conversationId,
                    SenderId = thread[m].Item1,
                    MessageText = thread[m].Item2,
                    CreatedAt = created.AddMinutes(m * 20),
                    IsRead = m < 3
                });
            }
        }

        // ≥5 completed transactions on accepted offers → products Sold
        var acceptedOffers = offers
            .Where(o => o.Status == OfferStatus.Accepted)
            .Take(5)
            .ToList();

        foreach (var offer in acceptedOffers)
        {
            var product = products.First(p => p.Id == offer.ProductId);
            product.Status = ProductStatus.Sold;
            product.UpdatedAt = now.AddDays(-1);

            var txId = Guid.NewGuid();
            var completedAt = now.AddDays(-2);
            transactions.Add(new Transaction
            {
                Id = txId,
                ProductId = offer.ProductId,
                OfferId = offer.Id,
                BuyerId = buyer.Id,
                SellerId = seller.Id,
                Amount = offer.Amount,
                Status = TransactionStatus.Completed,
                CreatedAt = completedAt.AddDays(-1),
                UpdatedAt = completedAt,
                CompletedAt = completedAt
            });

            // Two reviews per completed transaction (≥10 reviews)
            reviews.Add(new Review
            {
                Id = Guid.NewGuid(),
                ReviewerId = buyer.Id,
                ReviewedUserId = seller.Id,
                ProductId = offer.ProductId,
                TransactionId = txId,
                Rating = 4 + (reviews.Count % 2),
                Comment = $"Great seller for {product.Title}. Smooth meetup.",
                CreatedAt = completedAt.AddHours(2)
            });
            reviews.Add(new Review
            {
                Id = Guid.NewGuid(),
                ReviewerId = seller.Id,
                ReviewedUserId = buyer.Id,
                ProductId = offer.ProductId,
                TransactionId = txId,
                Rating = 5,
                Comment = "Reliable buyer, on-time payment and pickup.",
                CreatedAt = completedAt.AddHours(3)
            });
        }

        // ≥15 notifications for both users
        notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = seller.Id,
            Type = NotificationType.NewOffer,
            Title = "New offer received",
            Message = "Buyer offered 600,000 MMK on Lenovo ThinkPad T480.",
            ReferenceId = thinkPadOffer.Id.ToString(),
            IsRead = false,
            CreatedAt = now.AddDays(-5)
        });
        notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = buyer.Id,
            Type = NotificationType.CounterOffer,
            Title = "Counter offer received",
            Message = "Seller countered with 650,000 MMK.",
            ReferenceId = thinkPadCounter.Id.ToString(),
            IsRead = false,
            CreatedAt = now.AddDays(-4)
        });

        for (var i = 0; i < acceptedOffers.Count; i++)
        {
            var offer = acceptedOffers[i];
            var tx = transactions[i];
            notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = buyer.Id,
                Type = NotificationType.OfferAccepted,
                Title = "Offer accepted",
                Message = $"Your offer of {offer.Amount:N0} MMK was accepted.",
                ReferenceId = offer.Id.ToString(),
                IsRead = i > 1,
                CreatedAt = tx.CreatedAt
            });
            notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = buyer.Id,
                Type = NotificationType.TransactionUpdated,
                Title = "Transaction completed",
                Message = "Your purchase was marked completed.",
                ReferenceId = tx.Id.ToString(),
                IsRead = true,
                CreatedAt = tx.CompletedAt ?? now
            });
        }

        foreach (var review in reviews.Take(5))
        {
            notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = review.ReviewedUserId,
                Type = NotificationType.NewReview,
                Title = "New review received",
                Message = $"You received a {review.Rating}-star review.",
                ReferenceId = review.Id.ToString(),
                IsRead = false,
                CreatedAt = review.CreatedAt
            });
        }

        for (var i = 0; i < 3; i++)
        {
            notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = seller.Id,
                Type = NotificationType.NewMessage,
                Title = "New message",
                Message = "You have a new buyer message.",
                ReferenceId = conversations[i].Id.ToString(),
                IsRead = false,
                CreatedAt = now.AddHours(-(i + 1))
            });
        }

        context.Offers.AddRange(offers);
        context.Conversations.AddRange(conversations);
        context.Messages.AddRange(messages);
        context.Transactions.AddRange(transactions);
        context.Reviews.AddRange(reviews);
        context.Notifications.AddRange(notifications);
        await context.SaveChangesAsync();

        // Refresh trust scores after seeded history
        seller.TrustScore = 88;
        buyer.TrustScore = 72;
        await context.SaveChangesAsync();
    }

    private static Category CreateCategory(string name, string slug, string icon) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Slug = slug,
        Icon = icon
    };
}
