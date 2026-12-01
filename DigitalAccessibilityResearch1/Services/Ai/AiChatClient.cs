using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace DigitalAccessibilityResearch1.Services.Ai;

public sealed record AiChatMessage(string Role, string Content);

public sealed record AiChatResult(string Content, string Model, int? PromptTokens, int? CompletionTokens, long LatencyMs);

public enum AiFailureKind
{
    NotConfigured,
    RateLimited,
    DailyLimit,
    Timeout,
    ProviderError,
    InvalidResponse
}

public sealed class AiUnavailableException : Exception
{
    public AiUnavailableException(AiFailureKind kind, string message, Exception? inner = null)
        : base(message, inner) => Kind = kind;

    public AiFailureKind Kind { get; }
}

/// <summary>Provider-neutral chat completion. Business logic depends on this, not on a vendor SDK.</summary>
public interface IAiChatClient
{
    Task<AiChatResult> CompleteAsync(IReadOnlyList<AiChatMessage> messages, CancellationToken cancellationToken, int? maxCompletionTokens = null);
}

/// <summary>
/// Calls an OpenAI-compatible /chat/completions endpoint (Groq, Ollama, ...).
/// Never logs prompts, responses or the API key.
/// </summary>
public sealed class OpenAiCompatibleChatClient : IAiChatClient
{
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(2);

    private readonly HttpClient _http;
    private readonly AiOptions _options;
    private readonly ILogger<OpenAiCompatibleChatClient> _logger;

    public OpenAiCompatibleChatClient(HttpClient http, IOptions<AiOptions> options, ILogger<OpenAiCompatibleChatClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<AiChatResult> CompleteAsync(IReadOnlyList<AiChatMessage> messages, CancellationToken cancellationToken, int? maxCompletionTokens = null)
    {
        if (!_options.IsConfigured)
            throw new AiUnavailableException(AiFailureKind.NotConfigured, "AI provider is not configured.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.TimeoutSeconds)));
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var maxTokens = maxCompletionTokens ?? _options.MaxCompletionTokens;
            using var response = await SendWithOneRetryAsync(messages, maxTokens, timeout.Token);
            if (!response.IsSuccessStatusCode)
                throw await ToFailureAsync(response, timeout.Token);

            var result = await ParseAsync(response, stopwatch, timeout.Token);
            _logger.LogInformation("AI completion succeeded in {LatencyMs} ms ({Model}).", result.LatencyMs, result.Model);
            return result;
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("AI completion timed out after {Seconds} s.", _options.TimeoutSeconds);
            throw new AiUnavailableException(AiFailureKind.Timeout, "The AI provider did not respond in time.", ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("AI provider could not be reached: {Error}", ex.Message);
            throw new AiUnavailableException(AiFailureKind.ProviderError, "The AI provider could not be reached.", ex);
        }
    }

    private async Task<HttpResponseMessage> SendWithOneRetryAsync(IReadOnlyList<AiChatMessage> messages, int maxTokens, CancellationToken token)
    {
        var response = await _http.SendAsync(BuildRequest(messages, maxTokens), token);
        if (response.StatusCode != HttpStatusCode.TooManyRequests) return response;

        // Retry once only when the provider asks for a short wait; never block a page request for long.
        var delay = response.Headers.RetryAfter?.Delta;
        if (delay is null || delay > MaxRetryDelay) return response;
        response.Dispose();
        await Task.Delay(delay.Value, token);
        return await _http.SendAsync(BuildRequest(messages, maxTokens), token);
    }

    private HttpRequestMessage BuildRequest(IReadOnlyList<AiChatMessage> messages, int maxTokens)
    {
        var body = new Dictionary<string, object?>
        {
            ["model"] = _options.Model,
            ["messages"] = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray(),
            ["temperature"] = _options.Temperature,
            ["max_completion_tokens"] = maxTokens
        };
        if (!string.IsNullOrWhiteSpace(_options.ReasoningEffort)) body["reasoning_effort"] = _options.ReasoningEffort;
        if (_options.IncludeReasoning.HasValue) body["include_reasoning"] = _options.IncludeReasoning.Value;
        if (_options.UseJsonMode) body["response_format"] = new { type = "json_object" };

        var request = new HttpRequestMessage(HttpMethod.Post, _options.ChatCompletionsUri)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        return request;
    }

    private async Task<AiUnavailableException> ToFailureAsync(HttpResponseMessage response, CancellationToken token)
    {
        var status = (int)response.StatusCode;
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            _logger.LogWarning("AI provider rate limit reached (429).");
            return new AiUnavailableException(AiFailureKind.RateLimited, "The AI provider rate limit was reached.");
        }

        // Provider error bodies describe the request problem; they never contain our prompt or key.
        var detail = await response.Content.ReadAsStringAsync(token);
        if (detail.Length > 300) detail = detail[..300];
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            _logger.LogError("AI provider rejected the API key ({Status}). Check Ai:ApiKey. {Detail}", status, detail);
        else
            _logger.LogWarning("AI provider returned {Status}. {Detail}", status, detail);
        return new AiUnavailableException(AiFailureKind.ProviderError, $"The AI provider returned HTTP {status}.");
    }

    private static async Task<AiChatResult> ParseAsync(HttpResponseMessage response, Stopwatch stopwatch, CancellationToken token)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(token);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: token);
            var root = json.RootElement;
            var content = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            if (string.IsNullOrWhiteSpace(content))
                throw new AiUnavailableException(AiFailureKind.InvalidResponse, "The AI provider returned an empty answer.");

            int? Usage(string name) =>
                root.TryGetProperty("usage", out var usage) && usage.TryGetProperty(name, out var value)
                && value.TryGetInt32(out var number) ? number : null;

            var model = root.TryGetProperty("model", out var m) ? m.GetString() ?? "" : "";
            return new AiChatResult(content, model, Usage("prompt_tokens"), Usage("completion_tokens"), stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new AiUnavailableException(AiFailureKind.InvalidResponse, "The AI provider response could not be read.", ex);
        }
    }
}
