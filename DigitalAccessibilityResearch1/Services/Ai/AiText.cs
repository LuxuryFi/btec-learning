using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DigitalAccessibilityResearch1.Services.Ai;

/// <summary>Shared helpers for building prompts and validating AI output.</summary>
public static class AiText
{
    // WCAG success criterion numbers such as 1.4.3 (not version numbers like 2.2 or ratios like 4.5:1).
    private static readonly Regex WcagNumber = new(@"(?<![\d.])[1-4]\.\d{1,2}\.\d{1,2}(?![\d.])", RegexOptions.Compiled);

    // Contrast ratios (4.5:1) and percentages (200%, 200 percent).
    private static readonly Regex Ratio = new(@"\b\d+(?:\.\d+)?\s*:\s*1\b", RegexOptions.Compiled);
    private static readonly Regex Percent = new(@"\b\d+(?:\.\d+)?\s*(?:%|percent\b)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Facts that AI output states but the source material does not: WCAG criterion numbers,
    /// contrast ratios and percentages. These are where a wrong value would teach something false.
    /// </summary>
    public static List<string> UnsupportedFacts(IEnumerable<string> output, string source)
    {
        static IEnumerable<string> Facts(string text) =>
            WcagNumber.Matches(text).Select(m => m.Value)
                .Concat(Ratio.Matches(text).Select(m => Regex.Replace(m.Value, @"\s", "")))
                .Concat(Percent.Matches(text).Select(m => Regex.Match(m.Value, @"\d+(?:\.\d+)?").Value + "%"));

        var known = Facts(source).ToHashSet();
        return output.SelectMany(Facts).Where(f => !known.Contains(f)).Distinct().ToList();
    }

    /// <summary>Finds the JSON object in a model reply (models sometimes add code fences or text around it).</summary>
    public static bool TryParseObject(string raw, out JsonDocument? document)
    {
        document = null;
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start < 0 || end <= start) return false;
        try
        {
            document = JsonDocument.Parse(raw[start..(end + 1)]);
            return document.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static JsonElement? Property(JsonElement obj, string name) =>
        obj.EnumerateObject().Where(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            .Select(p => (JsonElement?)p.Value).FirstOrDefault();

    public static string? String(JsonElement obj, string name) =>
        Property(obj, name) is { ValueKind: JsonValueKind.String } v ? v.GetString()?.Trim() : null;

    public static List<string> Strings(JsonElement obj, string name) =>
        Property(obj, name) is { ValueKind: JsonValueKind.Array } array
            ? array.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String)
                .Select(x => x.GetString()!.Trim()).Where(x => x.Length > 0).ToList()
            : new List<string>();

    /// <summary>Removes tags that would let source text close the prompt's data sections early.</summary>
    public static string Neutralise(string? text, params string[] tags)
    {
        var names = string.Join("|", tags.Select(Regex.Escape));
        return Regex.Replace(text ?? string.Empty, $@"</?\s*({names})\b[^>]*>", "", RegexOptions.IgnoreCase);
    }

    public static string Cap(string text, int max)
    {
        if (text.Length <= max) return text;
        var cut = text.LastIndexOf(' ', max);
        return text[..(cut > max / 2 ? cut : max)] + "…";
    }

    public static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
