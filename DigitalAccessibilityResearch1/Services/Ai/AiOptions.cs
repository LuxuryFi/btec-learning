namespace DigitalAccessibilityResearch1.Services.Ai;

/// <summary>
/// Bound from the "Ai" configuration section. Any OpenAI-compatible chat-completions
/// endpoint works (Groq by default; Ollama via http://localhost:11434/v1/).
/// The API key is a secret: User Secrets or the Ai__ApiKey environment variable only.
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public bool Enabled { get; set; } = true;

    public string Provider { get; set; } = "Groq";

    public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1/";

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "openai/gpt-oss-120b";

    /// <summary>Groq gpt-oss models accept low/medium/high. Leave empty for providers that do not support it.</summary>
    public string? ReasoningEffort { get; set; } = "low";

    /// <summary>false asks Groq to omit the reasoning text from the response. Null = do not send.</summary>
    public bool? IncludeReasoning { get; set; } = false;

    /// <summary>Send response_format json_object. Off by default because support differs per model.</summary>
    public bool UseJsonMode { get; set; }

    public double Temperature { get; set; } = 0.2;

    /// <summary>Includes reasoning tokens on reasoning models, so keep headroom above the visible answer length.</summary>
    public int MaxCompletionTokens { get; set; } = 1500;

    public int TimeoutSeconds { get; set; } = 25;

    public int RequestsPerMinutePerUser { get; set; } = 5;

    /// <summary>Provider calls per user per UTC day. Cached answers do not count.</summary>
    public int DailyRequestsPerUser { get; set; } = 40;

    public int MaxLessonContentChars { get; set; } = 8000;

    public bool IsConfigured =>
        Enabled
        && !string.IsNullOrWhiteSpace(ApiKey)
        && !string.IsNullOrWhiteSpace(Model)
        && Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.IsLoopback);

    public Uri ChatCompletionsUri =>
        new(new Uri(BaseUrl.EndsWith('/') ? BaseUrl : BaseUrl + "/"), "chat/completions");
}
