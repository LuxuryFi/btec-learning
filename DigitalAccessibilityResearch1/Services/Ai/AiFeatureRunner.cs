using System.Text.Json;
using Microsoft.Extensions.Options;

namespace DigitalAccessibilityResearch1.Services.Ai;

public delegate bool AiOutputParser<T>(string raw, out T? value, out string error);

public sealed class AiFeatureRequest<T> where T : class
{
    public required string UserId { get; init; }
    public required string Feature { get; init; }
    public required string PromptVersion { get; init; }

    /// <summary>Null disables caching (e.g. when the prompt contains learner-written text).</summary>
    public string? CacheKey { get; init; }
    public int LessonId { get; init; }
    public int? MaxCompletionTokens { get; init; }
    public required Func<IReadOnlyList<AiChatMessage>> BuildMessages { get; init; }
    public required AiOutputParser<T> Parse { get; init; }
}

public sealed record AiRunResult<T>(T? Value, AiFailureKind? Failure, bool FromCache) where T : class;

/// <summary>
/// The common path for every AI feature: configuration check → shared cache → per-user
/// daily limit → provider call → output validation → cache and usage log.
/// Failures are returned, not thrown, so each feature can fall back to non-AI content.
/// </summary>
public sealed class AiFeatureRunner
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IAiChatClient _client;
    private readonly IAiResponseCache _cache;
    private readonly IAiUsageLog _usage;
    private readonly AiOptions _options;
    private readonly ILogger<AiFeatureRunner> _logger;
    private readonly TimeProvider _time;

    public AiFeatureRunner(IAiChatClient client, IAiResponseCache cache, IAiUsageLog usage,
        IOptions<AiOptions> options, ILogger<AiFeatureRunner> logger, TimeProvider? time = null)
    {
        _client = client;
        _cache = cache;
        _usage = usage;
        _options = options.Value;
        _logger = logger;
        _time = time ?? TimeProvider.System;
    }

    public AiOptions Options => _options;

    public bool IsAvailable => _options.IsConfigured;

    public async Task<AiRunResult<T>> RunAsync<T>(AiFeatureRequest<T> request, CancellationToken cancellationToken) where T : class
    {
        if (!_options.IsConfigured) return new(null, AiFailureKind.NotConfigured, false);

        if (request.CacheKey != null)
        {
            var cached = await _cache.GetAsync(request.CacheKey, cancellationToken);
            var value = cached?.PayloadJson is { Length: > 0 } payload ? Deserialize<T>(payload) : null;
            if (value != null)
            {
                await RecordAsync(request, AiOutcomes.CacheHit, null, cancellationToken);
                return new(value, null, true);
            }
        }

        var todayUtc = _time.GetUtcNow().UtcDateTime.Date;
        if (await _usage.CountProviderCallsSinceAsync(request.UserId, todayUtc, cancellationToken) >= _options.DailyRequestsPerUser)
        {
            await RecordAsync(request, nameof(AiFailureKind.DailyLimit), null, cancellationToken);
            return new(null, AiFailureKind.DailyLimit, false);
        }

        AiChatResult completion;
        try
        {
            completion = await _client.CompleteAsync(request.BuildMessages(), cancellationToken, request.MaxCompletionTokens);
        }
        catch (AiUnavailableException ex)
        {
            await RecordAsync(request, ex.Kind.ToString(), null, cancellationToken);
            return new(null, ex.Kind, false);
        }

        if (!request.Parse(completion.Content, out var parsed, out var error) || parsed == null)
        {
            _logger.LogWarning("AI output rejected ({Feature}, lesson {LessonId}): {Reason}", request.Feature, request.LessonId, error);
            await RecordAsync(request, nameof(AiFailureKind.InvalidResponse), completion, cancellationToken);
            return new(null, AiFailureKind.InvalidResponse, false);
        }

        if (request.CacheKey != null)
        {
            await _cache.SetAsync(new AiResponseCacheEntry
            {
                Id = request.CacheKey,
                Feature = request.Feature,
                PromptVersion = request.PromptVersion,
                Model = _options.Model,
                LessonId = request.LessonId,
                PayloadJson = JsonSerializer.Serialize(parsed, Json),
                CreatedAtUtc = _time.GetUtcNow().UtcDateTime
            }, cancellationToken);
        }
        await RecordAsync(request, AiOutcomes.Success, completion, cancellationToken);
        return new(parsed, null, false);
    }

    private static T? Deserialize<T>(string payload) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(payload, Json); }
        catch (JsonException) { return null; }
    }

    private async Task RecordAsync<T>(AiFeatureRequest<T> request, string outcome, AiChatResult? completion, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            await _usage.RecordAsync(new AiUsageLogEntry
            {
                UserId = request.UserId,
                Feature = request.Feature,
                Outcome = outcome,
                Model = completion?.Model is { Length: > 0 } m ? m : _options.Model,
                LatencyMs = completion?.LatencyMs ?? 0,
                PromptTokens = completion?.PromptTokens,
                CompletionTokens = completion?.CompletionTokens,
                CreatedAtUtc = _time.GetUtcNow().UtcDateTime
            }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Usage logging must never break the learning flow.
            _logger.LogWarning(ex, "Could not record AI usage.");
        }
    }

    public static string FallbackMessage(AiFailureKind? failure) => failure switch
    {
        null => "",
        AiFailureKind.NotConfigured => "AI features are not set up on this server.",
        AiFailureKind.RateLimited => "The AI service is busy right now. Please try again in a minute.",
        AiFailureKind.DailyLimit => "You have reached today's limit for AI requests. It resets at midnight (UTC).",
        AiFailureKind.Timeout => "The AI service took too long to respond. Please try again later.",
        _ => "The AI service could not produce a reliable answer this time."
    };
}
