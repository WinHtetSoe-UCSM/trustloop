using TrustLoop.Api.Data;
using TrustLoop.Api.Extensions;
using TrustLoop.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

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

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        await DbSeeder.SeedAsync(db);
        app.Logger.LogInformation("Database seed completed.");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();

public partial class Program;
