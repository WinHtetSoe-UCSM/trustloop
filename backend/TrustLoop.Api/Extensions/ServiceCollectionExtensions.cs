using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using TrustLoop.Api.AI;
using TrustLoop.Api.Configuration;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Services.Implementations;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTrustLoopServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = NormalizeNpgsqlConnectionString(
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured."));

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        var jwtKey = configuration["JWT:KEY"]
            ?? throw new InvalidOperationException("JWT:KEY is not configured.");
        var issuer = configuration["JWT:ISSUER"] ?? "TrustLoop";
        var audience = configuration["JWT:AUDIENCE"] ?? "TrustLoopClient";

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = issuer,
                    ValidAudience = audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/chat"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();
        services.AddSignalR();

        services.AddCors(options =>
        {
            options.AddPolicy("DevCors", policy =>
            {
                var origins = configuration.GetSection("Cors:Origins").Get<string[]>()
                    ??
                    [
                        "http://localhost:4200",
                        "http://127.0.0.1:4200"
                    ];

                policy.WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<IProductImageService, ProductImageService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IOfferService, OfferService>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<ITrustScoreService, TrustScoreService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IProductPricingService, ProductPricingService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<IListingAnalysisService, ListingAnalysisService>();
        services.AddScoped<IAiService, AiService>();

        var aiSection = configuration.GetSection(AiOptions.SectionName);
        services.Configure<AiOptions>(options =>
        {
            aiSection.Bind(options);
            // Support both AI__APIKEY and legacy AI_API_KEY
            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                options.ApiKey = configuration["AI:APIKEY"]
                    ?? configuration["AI_API_KEY"]
                    ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(options.Provider))
            {
                options.Provider = configuration["AI:PROVIDER"] ?? "OpenAI";
            }

            if (string.IsNullOrWhiteSpace(options.Model))
            {
                options.Model = configuration["AI:MODEL"] ?? "gpt-4o-mini";
            }

            if (string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                options.BaseUrl = configuration["AI:BASEURL"] ?? "https://api.openai.com/v1";
            }
        });

        services.AddHttpClient<IAiProvider, OpenAiProvider>((sp, client) =>
        {
            var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.TimeoutSeconds, 10, 120));
        });

        var aiLimit = configuration.GetValue("AI:MaxRequestsPerMinute", 20);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("ai", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.User.Identity?.Name
                        ?? httpContext.Connection.RemoteIpAddress?.ToString()
                        ?? "anonymous",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = Math.Clamp(aiLimit, 5, 120),
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });

        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddHealthChecks();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "TrustLoop API",
                Version = "v1",
                Description = "AI-powered second-hand marketplace API"
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter your JWT token"
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }

    /// <summary>
    /// Render/Fly often provide postgres:// URIs and require SSL for remote Postgres.
    /// </summary>
    internal static string NormalizeNpgsqlConnectionString(string connectionString)
    {
        if (connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(connectionString);
            var userInfo = uri.UserInfo.Split(':', 2);
            var user = Uri.UnescapeDataString(userInfo[0]);
            var pass = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
            var database = uri.AbsolutePath.Trim('/');
            var port = uri.Port > 0 ? uri.Port : 5432;
            connectionString =
                $"Host={uri.Host};Port={port};Database={database};Username={user};Password={pass};SSL Mode=Require";
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var isLocal = string.Equals(builder.Host, "localhost", StringComparison.OrdinalIgnoreCase)
            || string.Equals(builder.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase);

        if (!isLocal && builder.SslMode is SslMode.Disable or SslMode.Prefer or SslMode.Allow)
        {
            builder.SslMode = SslMode.Require;
        }

        return builder.ConnectionString;
    }
}
