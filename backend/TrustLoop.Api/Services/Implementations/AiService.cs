using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TrustLoop.Api.AI;
using TrustLoop.Api.AI.Prompts;
using TrustLoop.Api.Data;
using TrustLoop.Api.Models.DTOs;
using TrustLoop.Api.Models.Entities;
using TrustLoop.Api.Models.Enums;
using TrustLoop.Api.Services.Interfaces;

namespace TrustLoop.Api.Services.Implementations;

public class AiService : IAiService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAiProvider _provider;
    private readonly AppDbContext _db;
    private readonly IProductService _products;
    private readonly IProductPricingService _pricing;
    private readonly IRecommendationService _recommendations;
    private readonly IListingAnalysisService _listingAnalysis;
    private readonly ILogger<AiService> _logger;

    public AiService(
        IAiProvider provider,
        AppDbContext db,
        IProductService products,
        IProductPricingService pricing,
        IRecommendationService recommendations,
        IListingAnalysisService listingAnalysis,
        ILogger<AiService> logger)
    {
        _provider = provider;
        _db = db;
        _products = products;
        _pricing = pricing;
        _recommendations = recommendations;
        _listingAnalysis = listingAnalysis;
        _logger = logger;
    }

    public async Task<AiChatResponse> ChatAsync(AiChatRequest request, string? userId, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var unavailable = new AiChatResponse
        {
            Message = "AI assistance is temporarily unavailable. You can still browse and search products normally.",
            Intent = "general",
            AiAvailable = false
        };

        try
        {
            var contextProducts = await BuildMarketplaceContextAsync(request.ProductId, ct);
            var contextJson = JsonSerializer.Serialize(contextProducts);

            if (!_provider.IsAvailable)
            {
                // Lightweight heuristic for demo Burmese/English search intents without LLM
                var heuristic = HeuristicSearchFilters(request.Message);
                if (heuristic.MaxPrice.HasValue || heuristic.Keywords.Count > 0 || heuristic.CategoryId.HasValue)
                {
                    var found = await SearchWithFiltersAsync(heuristic, userId, ct);
                    await LogAsync(userId, "chat", true, sw.ElapsedMilliseconds, null, null);
                    return new AiChatResponse
                    {
                        Message = found.Count > 0
                            ? BuildHeuristicChatMessage(request.Message, found.Count)
                            : "I couldn't find matching listings right now. Try browsing categories or adjusting your budget.",
                        Intent = "product_search",
                        Filters = heuristic,
                        Products = found,
                        AiAvailable = false,
                        SuggestedQuestions =
                        [
                            "Is this price fair?",
                            "What should I check before buying?",
                            "Find something under 500,000 MMK"
                        ]
                    };
                }

                await LogAsync(userId, "chat", false, sw.ElapsedMilliseconds, null, "not_configured");
                return unavailable;
            }

            var messages = new List<AiChatMessage>
            {
                new("system", AiPromptLibrary.ConciergeSystem(contextJson))
            };
            foreach (var h in request.History.TakeLast(8))
            {
                var role = h.Role is "assistant" or "system" ? h.Role : "user";
                messages.Add(new AiChatMessage(role, h.Content));
            }

            messages.Add(new AiChatMessage("user", request.Message));

            var completion = await CompleteWithRetryAsync(messages, jsonMode: true, ct);
            if (!completion.Success)
            {
                await LogAsync(userId, "chat", false, sw.ElapsedMilliseconds, completion.TokenUsage, completion.ErrorCode);
                return unavailable;
            }

            var parsed = TryParseJson<ConciergePayload>(completion.Content);
            if (parsed is null)
            {
                await LogAsync(userId, "chat", false, sw.ElapsedMilliseconds, completion.TokenUsage, "invalid_json");
                return new AiChatResponse
                {
                    Message = "I had trouble understanding that. Try rephrasing your request.",
                    Intent = "general",
                    AiAvailable = false
                };
            }

            var filters = NormalizeFilters(parsed.Filters);
            List<ProductListDto> products = [];
            if (parsed.ProductIds is { Count: > 0 })
            {
                var allowed = contextProducts.Select(p => p.Id).ToHashSet();
                var ids = parsed.ProductIds.Where(id => allowed.Contains(id)).Take(6).ToList();
                foreach (var id in ids)
                {
                    var detail = await _products.GetProductByIdAsync(id, userId);
                    if (detail is not null)
                    {
                        products.Add(ToListDto(detail));
                    }
                }
            }

            if (products.Count == 0 && (filters.MaxPrice.HasValue || filters.Keywords.Count > 0 || filters.CategoryId.HasValue || !string.IsNullOrWhiteSpace(filters.SearchText)))
            {
                products = await SearchWithFiltersAsync(filters, userId, ct);
            }

            await LogAsync(userId, "chat", true, sw.ElapsedMilliseconds, completion.TokenUsage, null);
            return new AiChatResponse
            {
                Message = Clamp(parsed.Message ?? "Here is what I found.", 2000),
                Intent = SanitizeIntent(parsed.Intent),
                Filters = filters,
                Products = products,
                SuggestedQuestions = (parsed.SuggestedQuestions ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Take(5).ToList(),
                AiAvailable = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI chat failed");
            await LogAsync(userId, "chat", false, sw.ElapsedMilliseconds, null, "exception");
            return unavailable;
        }
    }

    public async Task<AiPriceEstimateResponse> EstimatePriceAsync(AiPriceEstimateRequest request, string? userId, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var categoryId = request.CategoryId ?? await ResolveCategoryIdAsync(request.Category, ct);
        var (comparables, min, max, median, insufficient) =
            await _pricing.GetComparablesAsync(categoryId, request.Brand, request.Model, request.Condition, request.Location, ct);

        if (insufficient || min is null || max is null || median is null)
        {
            await LogAsync(userId, "price-estimate", true, sw.ElapsedMilliseconds, null, null);
            return new AiPriceEstimateResponse
            {
                InsufficientData = true,
                Message = "Insufficient marketplace data",
                Comparables = comparables,
                Confidence = "Low",
                Reasoning = ["Not enough similar listings were found to estimate a reliable range."],
                AiAvailable = _provider.IsAvailable
            };
        }

        // Stats-first estimate
        var statsMin = RoundMoney(min.Value * 0.92m);
        var statsMax = RoundMoney(max.Value * 1.08m);
        var suggested = RoundMoney(median.Value);
        suggested = Math.Clamp(suggested, statsMin, statsMax);
        var confidence = comparables.Count >= 8 ? "High" : comparables.Count >= 4 ? "Medium" : "Low";
        var reasoning = new List<string>
        {
            $"Based on {comparables.Count} comparable TrustLoop listings",
            $"Observed range {FormatMmk(min.Value)} – {FormatMmk(max.Value)}",
            "AI estimates are informational only"
        };

        if (!string.IsNullOrWhiteSpace(request.Condition?.ToString()))
        {
            reasoning.Add($"Condition considered: {request.Condition}");
        }

        if (_provider.IsAvailable)
        {
            var userPayload = JsonSerializer.Serialize(new
            {
                request.Brand,
                request.Model,
                request.Condition,
                request.Age,
                request.Usage,
                request.Storage,
                request.Ram,
                request.Location,
                stats = new { min, max, median, count = comparables.Count },
                comparables = comparables.Take(8)
            });

            var completion = await CompleteWithRetryAsync(
            [
                new AiChatMessage("system", AiPromptLibrary.PriceEstimatorSystem()),
                new AiChatMessage("user", userPayload)
            ], jsonMode: true, ct);

            if (completion.Success)
            {
                var parsed = TryParseJson<PricePayload>(completion.Content);
                if (parsed is not null &&
                    parsed.MinPrice > 0 &&
                    parsed.MaxPrice >= parsed.MinPrice &&
                    parsed.SuggestedPrice >= parsed.MinPrice &&
                    parsed.SuggestedPrice <= parsed.MaxPrice)
                {
                    statsMin = RoundMoney(parsed.MinPrice);
                    statsMax = RoundMoney(parsed.MaxPrice);
                    suggested = RoundMoney(parsed.SuggestedPrice);
                    confidence = NormalizeConfidence(parsed.Confidence);
                    if (parsed.Reasoning is { Count: > 0 })
                    {
                        reasoning = parsed.Reasoning.Where(r => !string.IsNullOrWhiteSpace(r)).Take(6).ToList();
                    }

                    await LogAsync(userId, "price-estimate", true, sw.ElapsedMilliseconds, completion.TokenUsage, null);
                    return new AiPriceEstimateResponse
                    {
                        MinPrice = statsMin,
                        MaxPrice = statsMax,
                        SuggestedPrice = suggested,
                        Confidence = confidence,
                        Reasoning = reasoning,
                        Comparables = comparables,
                        AiAvailable = true
                    };
                }
            }
        }

        await LogAsync(userId, "price-estimate", true, sw.ElapsedMilliseconds, null, null);
        return new AiPriceEstimateResponse
        {
            MinPrice = statsMin,
            MaxPrice = statsMax,
            SuggestedPrice = suggested,
            Confidence = confidence,
            Reasoning = reasoning,
            Comparables = comparables,
            AiAvailable = _provider.IsAvailable
        };
    }

    public async Task<AiListingAssistantResponse> GenerateListingAsync(AiListingAssistantRequest request, string? userId, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        if (!_provider.IsAvailable)
        {
            await LogAsync(userId, "listing-assistant", false, sw.ElapsedMilliseconds, null, "not_configured");
            return new AiListingAssistantResponse
            {
                AiAvailable = false,
                Message = "AI assistance is temporarily unavailable.",
                SuggestedTitle = request.Title ?? string.Empty,
                SuggestedDescription = request.RawDescription,
                MissingInformation = ["AI unavailable — listing was not rewritten."]
            };
        }

        var payload = JsonSerializer.Serialize(request);
        var completion = await CompleteWithRetryAsync(
        [
            new AiChatMessage("system", AiPromptLibrary.ListingAssistantSystem()),
            new AiChatMessage("user", payload)
        ], jsonMode: true, ct);

        if (!completion.Success)
        {
            await LogAsync(userId, "listing-assistant", false, sw.ElapsedMilliseconds, completion.TokenUsage, completion.ErrorCode);
            return new AiListingAssistantResponse
            {
                AiAvailable = false,
                Message = "AI assistance is temporarily unavailable.",
                SuggestedTitle = request.Title ?? string.Empty,
                SuggestedDescription = request.RawDescription
            };
        }

        var parsed = TryParseJson<ListingAssistantPayload>(completion.Content);
        if (parsed is null)
        {
            await LogAsync(userId, "listing-assistant", false, sw.ElapsedMilliseconds, completion.TokenUsage, "invalid_json");
            return new AiListingAssistantResponse
            {
                AiAvailable = false,
                Message = "Could not generate a valid suggestion. Please try again.",
                SuggestedTitle = request.Title ?? string.Empty,
                SuggestedDescription = request.RawDescription
            };
        }

        await LogAsync(userId, "listing-assistant", true, sw.ElapsedMilliseconds, completion.TokenUsage, null);
        return new AiListingAssistantResponse
        {
            SuggestedTitle = Clamp(parsed.SuggestedTitle ?? request.Title ?? "", 200),
            SuggestedDescription = Clamp(parsed.SuggestedDescription ?? request.RawDescription, 5000),
            SuggestedHighlights = (parsed.SuggestedHighlights ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Take(8).ToList(),
            MissingInformation = (parsed.MissingInformation ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Take(8).ToList(),
            AiAvailable = true
        };
    }

    public async Task<AiListingAnalyzerResponse> AnalyzeListingAsync(AiListingAnalyzerRequest request, string? userId, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var heuristic = _listingAnalysis.AnalyzeHeuristically(request);

        if (!_provider.IsAvailable)
        {
            await LogAsync(userId, "listing-analyzer", true, sw.ElapsedMilliseconds, null, null);
            heuristic.AiAvailable = false;
            heuristic.Message = "Showing heuristic listing quality (AI provider unavailable).";
            return heuristic;
        }

        var completion = await CompleteWithRetryAsync(
        [
            new AiChatMessage("system", AiPromptLibrary.ListingAnalyzerSystem()),
            new AiChatMessage("user", JsonSerializer.Serialize(request))
        ], jsonMode: true, ct);

        if (!completion.Success)
        {
            await LogAsync(userId, "listing-analyzer", false, sw.ElapsedMilliseconds, completion.TokenUsage, completion.ErrorCode);
            heuristic.AiAvailable = false;
            return heuristic;
        }

        var parsed = TryParseJson<ListingAnalyzerPayload>(completion.Content);
        if (parsed is null)
        {
            await LogAsync(userId, "listing-analyzer", false, sw.ElapsedMilliseconds, completion.TokenUsage, "invalid_json");
            return heuristic;
        }

        await LogAsync(userId, "listing-analyzer", true, sw.ElapsedMilliseconds, completion.TokenUsage, null);
        return new AiListingAnalyzerResponse
        {
            Score = Math.Clamp(parsed.Score, 0, 100),
            Good = MergeUnique(heuristic.Good, parsed.Good),
            Missing = MergeUnique(heuristic.Missing, parsed.Missing),
            Suggestions = MergeUnique(heuristic.Suggestions, parsed.Suggestions),
            AiAvailable = true
        };
    }

    public async Task<AiRiskAnalysisResponse> AnalyzeRiskAsync(AiRiskAnalysisRequest request, string? userId, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        ProductDetailDto? product = null;
        if (request.ProductId.HasValue)
        {
            product = await _products.GetProductByIdAsync(request.ProductId.Value, userId);
            if (product is not null)
            {
                request.Title ??= product.Title;
                request.Description ??= product.Description;
                request.Price ??= product.Price;
                request.Condition ??= product.Condition;
                request.Brand ??= product.Brand;
                request.Model ??= product.Model;
                request.Location ??= product.Location;
                request.CategoryId ??= product.Category.Id;
                request.SellerId ??= product.Seller.Id;
            }
        }

        var (comparables, min, max, median, insufficient) = await _pricing.GetComparablesAsync(
            request.CategoryId, request.Brand, request.Model, request.Condition, null, ct);

        var indicators = new List<string>();
        var recommendations = new List<string>
        {
            "Meet in a safe public location",
            "Inspect the product before payment",
            "Keep communication on TrustLoop"
        };
        var questions = new List<string>
        {
            "How long has the device been used?",
            "Has it ever been repaired?",
            "Can I inspect/test it before buying?"
        };

        var score = 15;
        string? priceInsight = "Not enough similar listings to judge price.";
        if (!insufficient && min.HasValue && max.HasValue && request.Price.HasValue && median.HasValue)
        {
            if (request.Price.Value < median.Value * 0.65m)
            {
                score += 35;
                indicators.Add("Price is significantly below similar listings");
                priceInsight = "Price appears unusually low compared with similar TrustLoop listings.";
            }
            else if (request.Price.Value > median.Value * 1.45m)
            {
                score += 15;
                indicators.Add("Price is above many similar listings");
                priceInsight = "Price appears higher than many similar listings.";
            }
            else
            {
                priceInsight = "Likely within the normal range compared with similar listings.";
            }
        }

        var text = $"{request.Title} {request.Description}".ToLowerInvariant();
        if (Regex.IsMatch(text, @"urgent|act now|only today|outside (the )?app|transfer first|wire|whatsapp only|telegram only|အမြန်|အခုပဲ"))
        {
            score += 25;
            indicators.Add("Pressure language or requests that may move the deal outside the platform");
        }

        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length < 40)
        {
            score += 15;
            indicators.Add("Incomplete listing information");
        }

        ApplicationUser? seller = null;
        if (!string.IsNullOrWhiteSpace(request.SellerId))
        {
            seller = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.SellerId, ct);
            if (seller is not null)
            {
                var ageDays = (DateTime.UtcNow - seller.CreatedAt).TotalDays;
                var txCount = await _db.Transactions.CountAsync(t => t.SellerId == seller.Id, ct);
                if (ageDays < 14 || txCount == 0)
                {
                    score += 15;
                    indicators.Add("Seller has limited transaction history");
                }

                if (seller.TrustScore < 40)
                {
                    score += 10;
                    indicators.Add("Seller trust score is relatively low");
                }
            }
        }

        score = Math.Clamp(score, 0, 100);
        var level = score >= 70 ? "High" : score >= 40 ? "Medium" : "Low";
        var safetyInsight = level switch
        {
            "High" => "This listing contains several risk indicators. Verify carefully before proceeding.",
            "Medium" => "This listing contains some risk indicators worth reviewing.",
            _ => "Low risk indicators detected based on available signals."
        };

        if (_provider.IsAvailable)
        {
            var completion = await CompleteWithRetryAsync(
            [
                new AiChatMessage("system", AiPromptLibrary.RiskAnalyzerSystem()),
                new AiChatMessage("user", JsonSerializer.Serialize(new
                {
                    request,
                    seller = seller is null ? null : new
                    {
                        seller.TrustScore,
                        seller.IsVerified,
                        accountAgeDays = (DateTime.UtcNow - seller.CreatedAt).TotalDays
                    },
                    comparableStats = new { insufficient, min, max, median, count = comparables.Count }
                }))
            ], jsonMode: true, ct);

            if (completion.Success)
            {
                var parsed = TryParseJson<RiskPayload>(completion.Content);
                if (parsed is not null && IsValidRiskLevel(parsed.RiskLevel))
                {
                    // Never allow definitive scam accusations
                    var cleanIndicators = (parsed.Indicators ?? [])
                        .Where(i => !string.IsNullOrWhiteSpace(i))
                        .Where(i => !Regex.IsMatch(i, @"scammer|fraudster|criminal", RegexOptions.IgnoreCase))
                        .Take(8)
                        .ToList();

                    await LogAsync(userId, "risk-analysis", true, sw.ElapsedMilliseconds, completion.TokenUsage, null);
                    return new AiRiskAnalysisResponse
                    {
                        RiskLevel = NormalizeRisk(parsed.RiskLevel!, score),
                        Score = Math.Clamp(parsed.Score > 0 ? parsed.Score : score, 0, 100),
                        Indicators = cleanIndicators.Count > 0 ? cleanIndicators : indicators,
                        Recommendations = (parsed.Recommendations?.Count > 0 ? parsed.Recommendations : recommendations)!
                            .Where(x => !string.IsNullOrWhiteSpace(x)).Take(6).ToList(),
                        QuestionsToAsk = (parsed.QuestionsToAsk?.Count > 0 ? parsed.QuestionsToAsk : questions)!
                            .Where(x => !string.IsNullOrWhiteSpace(x)).Take(6).ToList(),
                        PriceInsight = Clamp(parsed.PriceInsight ?? priceInsight, 400),
                        SafetyInsight = Clamp(SanitizeSafetyText(parsed.SafetyInsight) ?? safetyInsight, 400),
                        Comparables = comparables.Take(6).ToList(),
                        AiAvailable = true
                    };
                }
            }
        }

        await LogAsync(userId, "risk-analysis", true, sw.ElapsedMilliseconds, null, null);
        return new AiRiskAnalysisResponse
        {
            RiskLevel = level,
            Score = score,
            Indicators = indicators,
            Recommendations = recommendations,
            QuestionsToAsk = questions,
            PriceInsight = priceInsight,
            SafetyInsight = safetyInsight,
            Comparables = comparables.Take(6).ToList(),
            AiAvailable = _provider.IsAvailable
        };
    }

    public async Task<AiSearchIntentResponse> SearchIntentAsync(AiSearchIntentRequest request, string? userId, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        AiSearchFilters filters;

        if (_provider.IsAvailable)
        {
            var categories = await _db.Categories.AsNoTracking()
                .Select(c => new { c.Id, c.Name, c.Slug })
                .ToListAsync(ct);
            var completion = await CompleteWithRetryAsync(
            [
                new AiChatMessage("system", AiPromptLibrary.SearchIntentSystem(JsonSerializer.Serialize(categories))),
                new AiChatMessage("user", request.Query)
            ], jsonMode: true, ct);

            if (completion.Success)
            {
                var parsed = TryParseJson<AiSearchFilters>(completion.Content);
                if (parsed is not null)
                {
                    filters = NormalizeFilters(parsed);
                    filters.SearchText ??= request.Query;
                    var products = await SearchWithFiltersAsync(filters, userId, ct);
                    await LogAsync(userId, "search", true, sw.ElapsedMilliseconds, completion.TokenUsage, null);
                    return new AiSearchIntentResponse
                    {
                        Filters = filters,
                        Products = products,
                        Explanation = BuildSearchExplanation(filters, products.Count),
                        AiAvailable = true
                    };
                }
            }
        }

        filters = HeuristicSearchFilters(request.Query);
        var heuristicProducts = await SearchWithFiltersAsync(filters, userId, ct);
        if (heuristicProducts.Count == 0 && !string.IsNullOrWhiteSpace(filters.Location))
        {
            var relaxed = NormalizeFilters(new AiSearchFilters
            {
                SearchText = filters.SearchText,
                Category = filters.Category,
                CategoryId = filters.CategoryId,
                MaxPrice = filters.MaxPrice,
                MinPrice = filters.MinPrice,
                Conditions = filters.Conditions,
                Keywords = filters.Keywords,
                Brand = filters.Brand,
                Model = filters.Model
            });
            heuristicProducts = await SearchWithFiltersAsync(relaxed, userId, ct);
            if (heuristicProducts.Count > 0)
            {
                filters = relaxed;
            }
        }
        await LogAsync(userId, "search", true, sw.ElapsedMilliseconds, null, _provider.IsAvailable ? "invalid_json" : "not_configured");
        return new AiSearchIntentResponse
        {
            Filters = filters,
            Products = heuristicProducts,
            Explanation = BuildSearchExplanation(filters, heuristicProducts.Count),
            AiAvailable = _provider.IsAvailable
        };
    }

    public Task<AiRecommendationResponse> GetRecommendationsAsync(string? userId, IEnumerable<Guid>? preferredCategoryIds, CancellationToken ct = default)
        => _recommendations.GetRecommendationsAsync(userId, preferredCategoryIds, ct);

    private async Task<AiCompletionResult> CompleteWithRetryAsync(List<AiChatMessage> messages, bool jsonMode, CancellationToken ct)
    {
        var first = await _provider.CompleteAsync(new AiCompletionRequest(messages, jsonMode), ct);
        if (first.Success && (!jsonMode || LooksLikeJson(first.Content)))
        {
            return first;
        }

        return await _provider.CompleteAsync(new AiCompletionRequest(messages, jsonMode), ct);
    }

    private async Task<List<MarketplaceContextItem>> BuildMarketplaceContextAsync(Guid? productId, CancellationToken ct)
    {
        var products = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.Status == ProductStatus.Active)
            .OrderByDescending(p => p.CreatedAt)
            .Take(25)
            .Select(p => new MarketplaceContextItem
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                Brand = p.Brand,
                Model = p.Model,
                Condition = p.Condition.ToString(),
                Location = p.Location,
                Category = p.Category.Name
            })
            .ToListAsync(ct);

        if (productId.HasValue)
        {
            var current = await _db.Products.AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.Id == productId.Value)
                .Select(p => new MarketplaceContextItem
                {
                    Id = p.Id,
                    Title = p.Title,
                    Price = p.Price,
                    Brand = p.Brand,
                    Model = p.Model,
                    Condition = p.Condition.ToString(),
                    Location = p.Location,
                    Category = p.Category.Name,
                    IsCurrent = true
                })
                .FirstOrDefaultAsync(ct);
            if (current is not null)
            {
                products.RemoveAll(p => p.Id == current.Id);
                products.Insert(0, current);
            }
        }

        return products;
    }

    private async Task<List<ProductListDto>> SearchWithFiltersAsync(AiSearchFilters filters, string? userId, CancellationToken ct)
    {
        ProductCondition? condition = null;
        if (filters.Conditions.Count > 0 && Enum.TryParse<ProductCondition>(filters.Conditions[0], true, out var c))
        {
            condition = c;
        }

        var search = filters.SearchText;
        if (string.IsNullOrWhiteSpace(search) && filters.Keywords.Count > 0)
        {
            // Prefer brand/model-like terms over use-case words that won't appear in titles
            var preferred = filters.Keywords.FirstOrDefault(k =>
                k.Contains("iphone", StringComparison.OrdinalIgnoreCase) ||
                k.Contains("macbook", StringComparison.OrdinalIgnoreCase));
            search = preferred;
        }

        // Category + budget is enough for broad laptop/phone intents — avoid title keyword misses
        if (filters.CategoryId.HasValue &&
            (string.Equals(filters.Category, "Laptops", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(filters.Category, "Phones", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(search, "laptop", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(search, "phone", StringComparison.OrdinalIgnoreCase)))
        {
            search = null;
        }

        var result = await _products.GetProductsAsync(new ProductQueryParams
        {
            Search = search,
            CategoryId = filters.CategoryId,
            MinPrice = filters.MinPrice,
            MaxPrice = filters.MaxPrice,
            Location = filters.Location,
            Condition = condition,
            Page = 1,
            PageSize = 8,
            Sort = "relevance"
        }, userId);

        return result.Items;
    }

    private async Task<Guid?> ResolveCategoryIdAsync(string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var n = name.Trim().ToLower();
        var cat = await _db.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Name.ToLower() == n || c.Slug.ToLower() == n, ct);
        return cat?.Id;
    }

    private AiSearchFilters HeuristicSearchFilters(string query)
    {
        var filters = new AiSearchFilters
        {
            SearchText = query,
            Keywords = []
        };

        var q = query.ToLowerInvariant();

        // Burmese သိန်း (100,000) — e.g. ၈ သိန်း / 8 သိန်း
        var thainMatch = Regex.Match(query, @"([၀-၉0-9\.]+)\s*သိန်း");
        if (thainMatch.Success && TryParseBurmeseNumber(thainMatch.Groups[1].Value, out var thains))
        {
            filters.MaxPrice = thains * 100_000m;
        }

        var underMatch = Regex.Match(q, @"(?:under|below|max|budget(?:\s*is)?(?:\s*around)?)\s*([0-9][0-9,\.]*)\s*(k|lakh|mmk|kyats?)?");
        if (!filters.MaxPrice.HasValue && underMatch.Success &&
            decimal.TryParse(underMatch.Groups[1].Value.Replace(",", ""), out var underVal))
        {
            var unit = underMatch.Groups[2].Value;
            filters.MaxPrice = unit is "k" ? underVal * 1000 : underVal < 10000 ? underVal * 1000 : underVal;
        }

        var million = Regex.Match(q, @"under\s*([0-9\.]+)\s*million");
        if (million.Success && decimal.TryParse(million.Groups[1].Value, out var mil))
        {
            filters.MaxPrice = mil * 1_000_000m;
        }

        if (q.Contains("laptop") || query.Contains("လက်တော့") || query.Contains("လပ်တော့"))
        {
            filters.Keywords.Add("laptop");
            filters.Category = "Laptops";
        }
        if (q.Contains("iphone") || q.Contains("phone") || query.Contains("ဖုန်း"))
        {
            filters.Keywords.Add(q.Contains("iphone") ? "iphone" : "phone");
            filters.Category = "Phones";
        }
        if (q.Contains("gaming"))
        {
            filters.Keywords.Add("gaming");
        }
        if (q.Contains("programming") || query.Contains("ပရိုဂရမ်") || query.Contains("ကျောင်း"))
        {
            filters.Category ??= "Laptops";
            if (!filters.Keywords.Contains("laptop"))
            {
                filters.Keywords.Add("laptop");
            }
        }

        // Prefer a short searchable term — do not require every keyword to appear in listings
        if (filters.Keywords.Count > 0)
        {
            filters.SearchText = filters.Keywords.Contains("laptop") ? "laptop"
                : filters.Keywords.Contains("iphone") ? "iphone"
                : filters.Keywords.Contains("phone") ? "phone"
                : filters.Keywords[0];
        }

        // Resolve category id synchronously via cached lookup later
        if (!string.IsNullOrWhiteSpace(filters.Category))
        {
            var cat = _db.Categories.AsNoTracking()
                .FirstOrDefault(c => c.Name.ToLower() == filters.Category.ToLower());
            filters.CategoryId = cat?.Id;
        }

        // Yangon / locations
        foreach (var loc in new[] { "Yangon", "Mandalay", "Naypyidaw" })
        {
            if (q.Contains(loc.ToLowerInvariant()))
            {
                filters.Location = loc;
                break;
            }
        }

        return NormalizeFilters(filters);
    }

    private AiSearchFilters NormalizeFilters(AiSearchFilters? filters)
    {
        filters ??= new AiSearchFilters();
        filters.Keywords = (filters.Keywords ?? [])
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Select(k => k.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();
        filters.Conditions = (filters.Conditions ?? [])
            .Where(c => Enum.TryParse<ProductCondition>(c, true, out _))
            .Select(c => Enum.Parse<ProductCondition>(c, true).ToString())
            .Distinct()
            .Take(5)
            .ToList();

        if (filters.MinPrice is < 0) filters.MinPrice = null;
        if (filters.MaxPrice is < 0) filters.MaxPrice = null;
        if (filters.MinPrice.HasValue && filters.MaxPrice.HasValue && filters.MinPrice > filters.MaxPrice)
        {
            (filters.MinPrice, filters.MaxPrice) = (filters.MaxPrice, filters.MinPrice);
        }

        if (filters.MaxPrice > 500_000_000m) filters.MaxPrice = 500_000_000m;
        if (!string.IsNullOrWhiteSpace(filters.Location))
        {
            filters.Location = Clamp(filters.Location.Trim(), 200);
        }

        if (filters.CategoryId is null && !string.IsNullOrWhiteSpace(filters.Category))
        {
            var cat = _db.Categories.AsNoTracking()
                .FirstOrDefault(c => c.Name.ToLower() == filters.Category.Trim().ToLower());
            filters.CategoryId = cat?.Id;
        }

        return filters;
    }

    private async Task LogAsync(string? userId, string feature, bool success, long durationMs, int? tokens, string? error)
    {
        try
        {
            _db.AiUsageLogs.Add(new AiUsageLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Feature = feature,
                Success = success,
                DurationMs = (int)Math.Min(durationMs, int.MaxValue),
                TokenUsage = tokens,
                ErrorCode = error,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            _logger.LogInformation("AI feature={Feature} success={Success} durationMs={Duration} tokens={Tokens} error={Error}",
                feature, success, durationMs, tokens, error);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write AI usage log");
        }
    }

    private static T? TryParseJson<T>(string content) where T : class
    {
        try
        {
            var json = ExtractJson(content);
            return JsonSerializer.Deserialize<T>(json, JsonOpts);
        }
        catch
        {
            return null;
        }
    }

    private static string ExtractJson(string content)
    {
        var trimmed = content.Trim();
        if (trimmed.StartsWith("```"))
        {
            var start = trimmed.IndexOf('{');
            var end = trimmed.LastIndexOf('}');
            if (start >= 0 && end > start)
            {
                return trimmed[start..(end + 1)];
            }
        }

        return trimmed;
    }

    private static bool LooksLikeJson(string content)
    {
        var t = content.TrimStart();
        return t.StartsWith('{') || t.StartsWith("```");
    }

    private static string SanitizeIntent(string? intent)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "product_search", "product_question", "recommendation", "general", "pricing", "safety"
        };
        return intent is not null && allowed.Contains(intent) ? intent.ToLowerInvariant() : "general";
    }

    private static string NormalizeConfidence(string? value)
        => value?.ToLowerInvariant() switch
        {
            "high" => "High",
            "low" => "Low",
            _ => "Medium"
        };

    private static bool IsValidRiskLevel(string? level)
        => level is not null && level is "Low" or "Medium" or "High" or "low" or "medium" or "high";

    private static string NormalizeRisk(string level, int fallbackScore)
    {
        var normalized = level.ToLowerInvariant() switch
        {
            "high" => "High",
            "medium" => "Medium",
            "low" => "Low",
            _ => fallbackScore >= 70 ? "High" : fallbackScore >= 40 ? "Medium" : "Low"
        };
        return normalized;
    }

    private static string? SanitizeSafetyText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (Regex.IsMatch(text, @"scammer|is a scam|fraudster", RegexOptions.IgnoreCase))
        {
            return "This listing contains several risk indicators.";
        }

        return text;
    }

    private static List<string> MergeUnique(IEnumerable<string> a, IEnumerable<string>? b)
        => a.Concat(b ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).Take(10).ToList();

    private static decimal RoundMoney(decimal value)
        => Math.Round(value / 1000m, 0, MidpointRounding.AwayFromZero) * 1000m;

    private static string FormatMmk(decimal value)
        => string.Create(CultureInfo.InvariantCulture, $"{value:N0} MMK");

    private static string Clamp(string value, int max)
        => value.Length <= max ? value : value[..max];

    private static string BuildSearchExplanation(AiSearchFilters filters, int count)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(filters.Category)) parts.Add(filters.Category);
        if (filters.MaxPrice.HasValue) parts.Add($"under {FormatMmk(filters.MaxPrice.Value)}");
        if (!string.IsNullOrWhiteSpace(filters.Location)) parts.Add($"in {filters.Location}");
        var focus = parts.Count > 0 ? string.Join(", ", parts) : "your request";
        return count > 0
            ? $"Found {count} listings matching {focus}."
            : $"No listings matched {focus} yet.";
    }

    private static string BuildHeuristicChatMessage(string userMessage, int count)
    {
        if (Regex.IsMatch(userMessage, @"[\u1000-\u109F]"))
        {
            return $"ဒီလိုရှာကြည့်တဲ့အခါ သင့် budget နဲ့ ကိုက်တဲ့ listing {count} ခု တွေ့ပါတယ်။ အောက်က products ကို ကြည့်ပါ။";
        }

        return $"I found {count} listings that may fit your needs.";
    }

    private static bool TryParseBurmeseNumber(string input, out decimal value)
    {
        var map = new Dictionary<char, char>
        {
            ['၀'] = '0', ['၁'] = '1', ['၂'] = '2', ['၃'] = '3', ['၄'] = '4',
            ['၅'] = '5', ['၆'] = '6', ['၇'] = '7', ['၈'] = '8', ['၉'] = '9'
        };
        var normalized = new string(input.Select(ch => map.TryGetValue(ch, out var d) ? d : ch).ToArray());
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private static ProductListDto ToListDto(ProductDetailDto d) => new()
    {
        Id = d.Id,
        Title = d.Title,
        Price = d.Price,
        PrimaryImage = d.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
        Condition = d.Condition,
        Status = d.Status,
        Location = d.Location,
        CategoryName = d.Category.Name,
        SellerName = d.Seller.Name,
        TrustScore = d.Seller.TrustScore,
        CreatedAt = d.CreatedAt,
        IsFavorite = d.IsFavorite
    };

    private sealed class MarketplaceContextItem
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? Brand { get; set; }
        public string? Model { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string? Location { get; set; }
        public string Category { get; set; } = string.Empty;
        public bool IsCurrent { get; set; }
    }

    private sealed class ConciergePayload
    {
        public string? Message { get; set; }
        public string? Intent { get; set; }
        public AiSearchFilters? Filters { get; set; }
        public List<Guid>? ProductIds { get; set; }
        public List<string>? SuggestedQuestions { get; set; }
    }

    private sealed class PricePayload
    {
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public decimal SuggestedPrice { get; set; }
        public string? Confidence { get; set; }
        public List<string>? Reasoning { get; set; }
    }

    private sealed class ListingAssistantPayload
    {
        public string? SuggestedTitle { get; set; }
        public string? SuggestedDescription { get; set; }
        public List<string>? SuggestedHighlights { get; set; }
        public List<string>? MissingInformation { get; set; }
    }

    private sealed class ListingAnalyzerPayload
    {
        public int Score { get; set; }
        public List<string>? Good { get; set; }
        public List<string>? Missing { get; set; }
        public List<string>? Suggestions { get; set; }
    }

    private sealed class RiskPayload
    {
        public string? RiskLevel { get; set; }
        public int Score { get; set; }
        public List<string>? Indicators { get; set; }
        public List<string>? Recommendations { get; set; }
        public List<string>? QuestionsToAsk { get; set; }
        public string? PriceInsight { get; set; }
        public string? SafetyInsight { get; set; }
    }
}
