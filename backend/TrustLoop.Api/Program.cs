using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.Data;
using TrustLoop.Api.Extensions;
using TrustLoop.Api.Hubs;
using TrustLoop.Api.Middleware;
using TrustLoop.Api.Models.Entities;

var builder = WebApplication.CreateBuilder(args);

// Cloud hosts (Render/Fly) inject PORT
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddTrustLoopServices(builder.Configuration);

var app = builder.Build();

app.Logger.LogInformation("TrustLoop API starting in {Environment}", app.Environment.EnvironmentName);

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "TrustLoop API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseCors("DevCors");

var uploadsPath = Path.Combine(app.Environment.ContentRootPath, "uploads");
Directory.CreateDirectory(uploadsPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads"
});

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapHealthChecks("/health");

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await DbSeeder.SeedAsync(db, userManager, roleManager);
        app.Logger.LogInformation("Database migrate + seed completed.");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "An error occurred while migrating/seeding the database.");
    }
}

app.Run();

public partial class Program;
