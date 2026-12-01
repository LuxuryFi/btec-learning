using System.Globalization;
using System.Text;
using DigitalAccessibilityResearch1.Models;

namespace DigitalAccessibilityResearch1.Services;

/// <summary>
/// Converts structured lesson content to and from the plain-text formats used in the
/// Admin lesson form, and splits body text into paragraphs and lists for rendering.
/// Nothing here produces HTML: views render the blocks with Razor encoding.
/// </summary>
public static class LessonText
{
    public abstract record Block;
    public sealed record Paragraph(string Text) : Block;
    public sealed record BulletList(IReadOnlyList<string> Items) : Block;

    private const string Fence = "```";

    /// <summary>Blank lines separate paragraphs; consecutive lines starting with "- " form a list.</summary>
    public static IReadOnlyList<Block> ToBlocks(string? text)
    {
        var blocks = new List<Block>();
        var paragraph = new List<string>();
        var list = new List<string>();

        void Flush()
        {
            if (paragraph.Count > 0) { blocks.Add(new Paragraph(string.Join(" ", paragraph))); paragraph.Clear(); }
            if (list.Count > 0) { blocks.Add(new BulletList(list.ToList())); list.Clear(); }
        }

        foreach (var raw in Lines(text))
        {
            var line = raw.Trim();
            if (line.Length == 0) { Flush(); continue; }
            if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                if (paragraph.Count > 0) Flush();
                list.Add(line[2..].Trim());
            }
            else
            {
                if (list.Count > 0) Flush();
                paragraph.Add(line);
            }
        }
        Flush();
        return blocks;
    }

    // ---------- Sections: "## [Kind] Heading", body text and ``` code fences ----------

    public static string FormatSections(IEnumerable<LessonSection> sections)
    {
        var sb = new StringBuilder();
        foreach (var section in sections)
        {
            if (sb.Length > 0) sb.AppendLine();
            sb.AppendLine($"## [{section.Kind}] {section.Heading}");
            if (!string.IsNullOrWhiteSpace(section.Body)) sb.AppendLine(section.Body.Trim());
            foreach (var code in section.CodeExamples)
            {
                sb.AppendLine();
                sb.AppendLine($"{Fence}{code.Language} {code.Caption}".TrimEnd());
                sb.AppendLine(code.Code.TrimEnd('\r', '\n'));
                sb.AppendLine(Fence);
            }
        }
        return sb.ToString().TrimEnd();
    }

    public static List<LessonSection> ParseSections(string? text, List<string> errors)
    {
        var sections = new List<LessonSection>();
        LessonSection? current = null;
        var body = new StringBuilder();
        CodeExample? code = null;
        var codeLines = new List<string>();
        var lineNumber = 0;

        void CloseSection()
        {
            if (current == null) return;
            current.Body = body.ToString().Trim();
            sections.Add(current);
            body.Clear();
        }

        foreach (var line in Lines(text))
        {
            lineNumber++;
            if (code != null)
            {
                if (line.Trim() == Fence)
                {
                    code.Code = string.Join("\n", codeLines);
                    current!.CodeExamples.Add(code);
                    code = null;
                    codeLines.Clear();
                }
                else codeLines.Add(line.TrimEnd());
                continue;
            }

            var trimmed = line.Trim();
            if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                CloseSection();
                current = ParseHeading(trimmed[3..].Trim(), lineNumber, errors);
                continue;
            }

            if (trimmed.StartsWith(Fence, StringComparison.Ordinal))
            {
                if (current == null) { errors.Add($"Sections line {lineNumber}: a code block must be inside a section."); continue; }
                var info = trimmed[Fence.Length..].Trim();
                var space = info.IndexOf(' ');
                code = new CodeExample
                {
                    Language = space < 0 ? info : info[..space],
                    Caption = space < 0 ? "" : info[(space + 1)..].Trim()
                };
                continue;
            }

            if (current == null)
            {
                if (trimmed.Length > 0) errors.Add($"Sections line {lineNumber}: text must come after a '## [Kind] Heading' line.");
                continue;
            }
            body.AppendLine(line.TrimEnd());
        }

        if (code != null) errors.Add("Sections: a code block is missing its closing ``` line.");
        CloseSection();
        return sections;
    }

    private static LessonSection ParseHeading(string heading, int lineNumber, List<string> errors)
    {
        var kind = LessonSectionKinds.Explanation;
        if (heading.StartsWith('['))
        {
            var close = heading.IndexOf(']');
            if (close > 0)
            {
                var requested = heading[1..close].Trim();
                var match = LessonSectionKinds.All.FirstOrDefault(k => k.Equals(requested, StringComparison.OrdinalIgnoreCase));
                if (match == null)
                    errors.Add($"Sections line {lineNumber}: unknown kind '{requested}'. Use {string.Join(", ", LessonSectionKinds.All)}.");
                else kind = match;
                heading = heading[(close + 1)..].Trim();
            }
        }
        if (heading.Length == 0) errors.Add($"Sections line {lineNumber}: the section heading is empty.");
        return new LessonSection { Kind = kind, Heading = heading };
    }

    // ---------- One item per line, fields separated by " | " ----------

    public static string FormatKeyTerms(IEnumerable<GlossaryTerm> terms) =>
        string.Join("\n", terms.Select(t => $"{t.Term} | {t.Definition}"));

    public static List<GlossaryTerm> ParseKeyTerms(string? text, List<string> errors) =>
        ParsePiped(text, "Key terms", 2, 2, errors, f => new GlossaryTerm { Term = f[0], Definition = f[1] });

    public static string FormatSelfCheck(IEnumerable<SelfCheckQuestion> items) =>
        string.Join("\n", items.Select(q => $"{q.Question} | {q.Answer}"));

    public static List<SelfCheckQuestion> ParseSelfCheck(string? text, List<string> errors) =>
        ParsePiped(text, "Self-check", 2, 2, errors, f => new SelfCheckQuestion { Question = f[0], Answer = f[1] });

    public static string FormatReferences(IEnumerable<LessonReference> references) =>
        string.Join("\n", references.Select(r => string.Join(" | ", new[] { r.Title, r.Publisher, r.Url, r.AccessedOn }).TrimEnd(' ', '|')));

    public static List<LessonReference> ParseReferences(string? text, List<string> errors)
    {
        return ParsePiped(text, "References", 3, 4, errors, f =>
        {
            var reference = new LessonReference { Title = f[0], Publisher = f[1], Url = f[2], AccessedOn = f.ElementAtOrDefault(3) ?? "" };
            if (!IsHttpUrl(reference.Url))
                errors.Add($"References: '{reference.Url}' is not a full http(s) address.");
            if (reference.AccessedOn.Length > 0 &&
                !DateOnly.TryParseExact(reference.AccessedOn, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                errors.Add($"References: accessed date '{reference.AccessedOn}' must use the format yyyy-MM-dd.");
            return reference;
        });
    }

    public static bool IsHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    private static List<T> ParsePiped<T>(string? text, string field, int min, int max, List<string> errors, Func<string[], T> create)
    {
        var items = new List<T>();
        var lineNumber = 0;
        foreach (var line in Lines(text))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = line.Split('|').Select(x => x.Trim()).ToArray();
            if (fields.Length < min || fields.Length > max || fields.Take(min).Any(string.IsNullOrEmpty))
            {
                errors.Add($"{field} line {lineNumber}: expected {min}{(max > min ? $"–{max}" : "")} parts separated by ' | '.");
                continue;
            }
            items.Add(create(fields));
        }
        return items;
    }

    private static IEnumerable<string> Lines(string? text) =>
        (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
}
