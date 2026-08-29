using System.Net;
using System.Text.Json;
using TrustLoop.Api.Models.DTOs;

namespace TrustLoop.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var message = _environment.IsDevelopment()
            ? "An unexpected error occurred. See server logs for details."
            : "An unexpected error occurred. Please try again later.";

        // Include exception detail when Diagnostics:ExposeErrors=true (useful on Render while debugging).
        var expose = string.Equals(
            Environment.GetEnvironmentVariable("Diagnostics__ExposeErrors")
            ?? Environment.GetEnvironmentVariable("Diagnostics:ExposeErrors"),
            "true",
            StringComparison.OrdinalIgnoreCase);

        var errors = (_environment.IsDevelopment() || expose)
            ? new List<string> { exception.GetType().Name, exception.Message, exception.InnerException?.Message ?? "" }
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList()
            : new List<string>();

        var payload = ApiResponse.FailMessage(message, errors);
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
