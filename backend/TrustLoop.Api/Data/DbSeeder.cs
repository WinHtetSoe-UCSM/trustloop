using TrustLoop.Api.Models.Entities;

namespace TrustLoop.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (context.Categories.Any())
        {
            return;
        }

        var categories = new List<Category>
        {
            Create("Electronics", "electronics", "cpu"),
            Create("Phones", "phones", "smartphone"),
            Create("Laptops", "laptops", "laptop"),
            Create("Furniture", "furniture", "sofa"),
            Create("Fashion", "fashion", "shirt"),
            Create("Vehicles", "vehicles", "car"),
            Create("Home Appliances", "home-appliances", "appliance"),
            Create("Gaming", "gaming", "gamepad"),
            Create("Books", "books", "book"),
            Create("Sports", "sports", "dumbbell"),
            Create("Other", "other", "box")
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();
    }

    private static Category Create(string name, string slug, string icon) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Slug = slug,
        Icon = icon
    };
}
