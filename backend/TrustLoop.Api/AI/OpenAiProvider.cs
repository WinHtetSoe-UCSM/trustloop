using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using TrustLoop.Api.Configuration;

namespace TrustLoop.Api.AI;

public class OpenAiProvider : IAiProvider
{
    private readonly HttpClient _http;
    private readonly AiOptions _options;
    private readonly ILogger<OpenAiProvider> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public OpenAiProvider(HttpClient http, IOptions<AiOptions> options, ILogger<OpenAiProvider> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public string Name => string.IsNullOrWhiteSpace(_options.Provider) ? "OpenAI" : _options.Provider;
    public bool IsAvailable => _options.IsConfigured;

    public async Task<AiCompletionResult> CompleteAsync(AiCompletionRequest request, CancellationToken cancellationToken = default)
    {
        if (!_options.IsConfigured)
        {
            return new AiCompletionResult(false, string.Empty, null, "not_configured", "AI provider is not configured.");
        }

        var payload = new Dictionary<string, object?>
        {
            ["model"] = _options.Model,
            ["temperature"] = request.Temperature ?? _options.Temperature,
            ["max_tokens"] = request.MaxTokens ?? _options.MaxTokens,
            ["messages"] = request.Messages.Select(m => new { role = m.Role, content = m.Content }).ToList()
        };

        if (request.JsonMode)
        {
            payload["response_format"] = new { type = "json_object" };
        }

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, CombineUrl(_options.BaseUrl, "chat/completions"));
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        try
        {
            using var response = await _http.SendAsync(httpRequest, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AI provider error {Status}: {Snippet}", (int)response.StatusCode, Truncate(body, 200));
                return new AiCompletionResult(false, string.Empty, null, "provider_error", $"AI provider returned {(int)response.StatusCode}.");
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var content = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
            int? tokens = null;
            if (root.TryGetProperty("usage", out var usage) && usage.TryGetProperty("total_tokens", out var total))
            {
                tokens = total.GetInt32();
            }

            return new AiCompletionResult(true, content.Trim(), tokens, null, null);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("AI provider timed out");
            return new AiCompletionResult(false, string.Empty, null, "timeout", "AI provider timed out.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI provider request failed");
            return new AiCompletionResult(false, string.Empty, null, "provider_error", "AI provider request failed.");
        }
    }

    private static string CombineUrl(string baseUrl, string path)
    {
        return $"{baseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
    }

    private static string Truncate(string value, int max)
        => value.Length <= max ? value : value[..max];
}
