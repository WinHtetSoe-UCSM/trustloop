namespace TrustLoop.Api.AI;

public record AiChatMessage(string Role, string Content);

public record AiCompletionRequest(
    IReadOnlyList<AiChatMessage> Messages,
    bool JsonMode = false,
    double? Temperature = null,
    int? MaxTokens = null);

public record AiCompletionResult(
    bool Success,
    string Content,
    int? TokenUsage,
    string? ErrorCode,
    string? ErrorMessage);

public interface IAiProvider
{
    string Name { get; }
    bool IsAvailable { get; }
    Task<AiCompletionResult> CompleteAsync(AiCompletionRequest request, CancellationToken cancellationToken = default);
}
