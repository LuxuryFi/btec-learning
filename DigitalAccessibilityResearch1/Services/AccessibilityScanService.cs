using System.Text.RegularExpressions;
using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services.Ai;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Services;

// ----- Data sent by the browser after running axe-core (validated before storing) -----

public sealed class ScanSubmission
{
    public string AxeVersion { get; set; } = "";
    public string Viewport { get; set; } = "";
    public List<PageSubmission> Pages { get; set; } = new();
}

public sealed class PageSubmission
{
    public string Url { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Error { get; set; }
    public int Passes { get; set; }
    public List<AxeRuleResult> Violations { get; set; } = new();
    public List<AxeRuleResult> Incomplete { get; set; } = new();
}

public sealed class AxeRuleResult
{
    public string Id { get; set; } = "";
    public string? Impact { get; set; }
    public string Help { get; set; } = "";
    public string Description { get; set; } = "";
    public string HelpUrl { get; set; } = "";
    public List<string> Tags { get; set; } = new();

    /// <summary>Total affected elements reported by axe (the browser sends only the first few nodes).</summary>
    public int? NodeCount { get; set; }
    public List<AxeNode> Nodes { get; set; } = new();
}

public sealed class AxeNode
{
    public List<string> Target { get; set; } = new();
    public string Html { get; set; } = "";
    public string FailureSummary { get; set; } = "";
}

public sealed record ScannablePage(string Url, string Label);

public sealed record ScanComparison(
    IReadOnlyList<(string PageUrl, string RuleId)> New,
    IReadOnlyList<(string PageUrl, string RuleId)> Resolved,
    int Persisting);

/// <summary>
/// Accessibility Scanner (M5): stores axe-core results for pages of this application,
/// compares scans, and links findings to the course lessons that teach the fix.
/// axe runs in the Admin's browser because it needs the rendered page (styles, contrast).
/// </summary>
public sealed class AccessibilityScanService
{
    public const int MaxPages = 60;
    public const int MaxNodesPerFinding = 10;

    /// <summary>axe tag sets used for the scan: WCAG 2.0/2.1/2.2 A and AA, plus best practices.</summary>
    public static readonly string[] AxeTags = { "wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice" };

    private static readonly HashSet<string> Impacts = new(StringComparer.Ordinal) { "critical", "serious", "moderate", "minor" };
    private static readonly Regex RuleIdPattern = new("^[a-z0-9-]{1,80}$", RegexOptions.Compiled);
    private static readonly Regex WcagTag = new(@"^wcag(\d)(\d)(\d{1,2})$", RegexOptions.Compiled);

    /// <summary>axe rules mapped to the lesson that teaches the fix (by lesson title).</summary>
    private static readonly Dictionary<string, string[]> RuleLessons = new(StringComparer.Ordinal)
    {
        ["image-alt"] = new[] { "Text Alternatives for Images" },
        ["input-image-alt"] = new[] { "Text Alternatives for Images" },
        ["role-img-alt"] = new[] { "Text Alternatives for Images" },
        ["svg-img-alt"] = new[] { "Text Alternatives for Images" },
        ["image-redundant-alt"] = new[] { "Text Alternatives for Images" },
        ["color-contrast"] = new[] { "Readable Text and Colour Contrast" },
        ["link-in-text-block"] = new[] { "Readable Text and Colour Contrast" },
        ["label"] = new[] { "Accessible Forms and Error Messages" },
        ["select-name"] = new[] { "Accessible Forms and Error Messages" },
        ["autocomplete-valid"] = new[] { "Accessible Forms and Error Messages" },
        ["form-field-multiple-labels"] = new[] { "Accessible Forms and Error Messages" },
        ["document-title"] = new[] { "Headings, Landmarks and Page Structure" },
        ["html-has-lang"] = new[] { "Headings, Landmarks and Page Structure" },
        ["html-lang-valid"] = new[] { "Headings, Landmarks and Page Structure" },
        ["heading-order"] = new[] { "Headings, Landmarks and Page Structure" },
        ["page-has-heading-one"] = new[] { "Headings, Landmarks and Page Structure" },
        ["empty-heading"] = new[] { "Headings, Landmarks and Page Structure" },
        ["bypass"] = new[] { "Headings, Landmarks and Page Structure" },
        ["region"] = new[] { "Headings, Landmarks and Page Structure" },
        ["landmark-one-main"] = new[] { "Headings, Landmarks and Page Structure" },
        ["landmark-unique"] = new[] { "Headings, Landmarks and Page Structure" },
        ["link-name"] = new[] { "Links, Buttons and Touch Targets" },
        ["button-name"] = new[] { "Links, Buttons and Touch Targets" },
        ["target-size"] = new[] { "Links, Buttons and Touch Targets" },
        ["identical-links-same-purpose"] = new[] { "Links, Buttons and Touch Targets" },
        ["scrollable-region-focusable"] = new[] { "Keyboard Navigation" },
        ["tabindex"] = new[] { "Keyboard Navigation" },
        ["nested-interactive"] = new[] { "Keyboard Navigation", "ARIA and Screen Reader Basics" },
        ["td-headers-attr"] = new[] { "Accessible Tables and Data" },
        ["th-has-data-cells"] = new[] { "Accessible Tables and Data" },
        ["table-duplicate-name"] = new[] { "Accessible Tables and Data" },
        ["video-caption"] = new[] { "Captions, Transcripts and Audio Description" },
        ["audio-caption"] = new[] { "Captions, Transcripts and Audio Description" },
        ["no-autoplay-audio"] = new[] { "Captions, Transcripts and Audio Description" },
        ["meta-viewport"] = new[] { "Zoom, Reflow and Text Spacing" },
        ["meta-viewport-large"] = new[] { "Zoom, Reflow and Text Spacing" },
        ["blink"] = new[] { "Motion, Animation and Time Limits" },
        ["marquee"] = new[] { "Motion, Animation and Time Limits" },
        ["meta-refresh"] = new[] { "Motion, Animation and Time Limits" }
    };

    private readonly MongoDbContext _db;
    private readonly LearningCatalog _catalog;

    public AccessibilityScanService(MongoDbContext db, LearningCatalog catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    /// <summary>Pages an Admin may scan. Only these URLs are accepted when results are saved.</summary>
    public async Task<List<ScannablePage>> GetScannablePagesAsync()
    {
        var pages = new List<ScannablePage>
        {
            new("/", "Home"),
            new("/Home/Help", "Help"),
            new("/Learning", "Learning Centre"),
            new("/Learning/MyLearning", "My Learning"),
            new("/Learning/Insights", "Insights"),
            new("/Learning/Recommendations", "Recommended"),
            new("/Learning/Achievements", "Achievements"),
            new("/Learning/Bookmarks", "Bookmarks"),
            new("/Survey", "Survey"),
            new("/Account/Profile", "Profile"),
            new("/Admin/Lessons", "Admin: lessons"),
            new("/Admin/FeedbackDashboard", "Admin: feedback dashboard"),
            new("/Admin/Users", "Admin: users"),
            new("/Resources", "Learning resources"),
            new("/ResourceAdmin", "Admin: learning resources")
        };
        pages.AddRange((await _catalog.GetAllAsync()).Select(l => new ScannablePage($"/Learning/Details/{l.Id}", "Lesson: " + l.Title)));
        var resources = await _db.LearningResources.Find(x => x.IsPublished).SortBy(x => x.Id).ToListAsync();
        pages.AddRange(resources.Select(r => r.IsVideo
            ? new ScannablePage($"/Resources/Watch/{r.Id}", "Video: " + r.Title)
            : new ScannablePage($"/Resources/Details/{r.Id}", "Document: " + r.Title)));
        return pages;
    }

    /// <summary>Converts axe tags such as "wcag111" or "wcag1410" to "1.1.1" / "1.4.10".</summary>
    public static string? WcagFromTag(string tag)
    {
        var match = WcagTag.Match(tag);
        return match.Success ? $"{match.Groups[1].Value}.{match.Groups[2].Value}.{match.Groups[3].Value}" : null;
    }

    /// <summary>Validates and trims browser-submitted results. Unknown pages and malformed rules are dropped.</summary>
    public static AccessibilityScan BuildScan(ScanSubmission submission, string userId, IReadOnlySet<string> allowedUrls, DateTime nowUtc)
    {
        var scan = new AccessibilityScan
        {
            StartedByUserId = userId,
            CreatedAtUtc = nowUtc,
            AxeVersion = Clip(submission.AxeVersion, 20),
            Viewport = Clip(submission.Viewport, 20)
        };

        foreach (var page in submission.Pages.Where(p => allowedUrls.Contains(p.Url)).DistinctBy(p => p.Url).Take(MaxPages))
        {
            var violations = page.Violations.Select(r => ToFinding(page.Url, r, ScanFindingKinds.Violation)).Where(f => f != null).Select(f => f!).ToList();
            var review = page.Incomplete.Select(r => ToFinding(page.Url, r, ScanFindingKinds.NeedsReview)).Where(f => f != null).Select(f => f!).ToList();
            scan.Pages.Add(new ScannedPage
            {
                Url = page.Url,
                Title = Clip(page.Title, 200),
                Violations = violations.Count,
                NeedsReview = review.Count,
                PassedRules = Math.Clamp(page.Passes, 0, 1000),
                Error = page.Error == null ? null : Clip(page.Error, 300)
            });
            scan.Findings.AddRange(violations);
            scan.Findings.AddRange(review);
        }

        scan.PageCount = scan.Pages.Count;
        scan.ViolationCount = scan.Findings.Count(f => f.Kind == ScanFindingKinds.Violation);
        scan.NeedsReviewCount = scan.Findings.Count(f => f.Kind == ScanFindingKinds.NeedsReview);
        scan.CriticalOrSeriousCount = scan.Findings.Count(f => f.Kind == ScanFindingKinds.Violation && f.Impact is "critical" or "serious");
        return scan;
    }

    private static ScanFinding? ToFinding(string pageUrl, AxeRuleResult rule, string kind)
    {
        if (!RuleIdPattern.IsMatch(rule.Id ?? "")) return null;
        var criteria = rule.Tags.Select(WcagFromTag).Where(x => x != null).Select(x => x!).Distinct().ToList();
        return new ScanFinding
        {
            PageUrl = pageUrl,
            RuleId = rule.Id!,
            Kind = kind,
            Impact = Impacts.Contains(rule.Impact ?? "") ? rule.Impact! : "",
            Help = Clip(rule.Help, 300),
            Description = Clip(rule.Description, 600),
            // Only Deque's documentation links are kept, so stored data cannot point users elsewhere.
            HelpUrl = rule.HelpUrl?.StartsWith("https://dequeuniversity.com/", StringComparison.Ordinal) == true ? Clip(rule.HelpUrl, 300) : "",
            WcagCriteria = criteria,
            BestPractice = criteria.Count == 0 && rule.Tags.Contains("best-practice"),
            NodeCount = Math.Clamp(Math.Max(rule.Nodes.Count, rule.NodeCount ?? 0), 0, 100_000),
            Nodes = rule.Nodes.Take(MaxNodesPerFinding).Select(n => new ScanNode
            {
                Target = Clip(string.Join(" ", n.Target ?? new()), 300),
                Html = Clip(n.Html, 400),
                FailureSummary = Clip(n.FailureSummary, 800)
            }).ToList()
        };
    }

    /// <summary>Violations that appeared or disappeared since the previous scan, by page and rule.</summary>
    public static ScanComparison Compare(AccessibilityScan current, AccessibilityScan? previous)
    {
        static HashSet<(string, string)> Keys(AccessibilityScan scan) =>
            scan.Findings.Where(f => f.Kind == ScanFindingKinds.Violation).Select(f => (f.PageUrl, f.RuleId)).ToHashSet();

        var now = Keys(current);
        if (previous == null) return new(Array.Empty<(string, string)>(), Array.Empty<(string, string)>(), now.Count);

        // Only pages scanned both times can be compared fairly.
        var commonPages = current.Pages.Select(p => p.Url).Intersect(previous.Pages.Select(p => p.Url)).ToHashSet();
        var before = Keys(previous).Where(k => commonPages.Contains(k.Item1)).ToHashSet();
        var nowCommon = now.Where(k => commonPages.Contains(k.Item1)).ToHashSet();
        return new(
            nowCommon.Except(before).OrderBy(k => k).ToList(),
            before.Except(nowCommon).OrderBy(k => k).ToList(),
            nowCommon.Intersect(before).Count());
    }

    /// <summary>
    /// Course lessons that teach how to fix a rule: first the explicit rule map, then any
    /// lesson whose text mentions one of the rule's WCAG criteria.
    /// </summary>
    public static List<Lesson> LessonsFor(string ruleId, IReadOnlyList<string> criteria, IReadOnlyList<Lesson> lessons, int max = 2)
    {
        var result = new List<Lesson>();
        if (RuleLessons.TryGetValue(ruleId, out var titles))
            result.AddRange(lessons.Where(l => titles.Contains(l.Title, StringComparer.OrdinalIgnoreCase)));

        foreach (var criterion in criteria)
        {
            var pattern = new Regex($@"(?<![\d.]){Regex.Escape(criterion)}(?![\d.])");
            result.AddRange(lessons.Where(l => pattern.IsMatch(LessonSourceText.Build(l)) ||
                                               l.Questions.Any(q => pattern.IsMatch(q.Explanation) || pattern.IsMatch(q.Text))));
        }
        return result.DistinctBy(l => l.Id).Take(max).ToList();
    }

    public async Task<int> SaveAsync(AccessibilityScan scan)
    {
        scan.Id = await _db.NextIdAsync("AccessibilityScans");
        await _db.AccessibilityScans.InsertOneAsync(scan);
        return scan.Id;
    }

    /// <summary>Recent scans without their findings (summary counts are stored on the document).</summary>
    public Task<List<AccessibilityScan>> GetHistoryAsync(int limit = 30) =>
        _db.AccessibilityScans.Find(FilterDefinition<AccessibilityScan>.Empty)
            .Project<AccessibilityScan>(Builders<AccessibilityScan>.Projection.Exclude(x => x.Findings))
            .SortByDescending(x => x.Id).Limit(limit).ToListAsync();

    public async Task<AccessibilityScan?> GetAsync(int id) =>
        await _db.AccessibilityScans.Find(x => x.Id == id).FirstOrDefaultAsync();

    public async Task<AccessibilityScan?> GetPreviousAsync(int id) =>
        await _db.AccessibilityScans.Find(x => x.Id < id).SortByDescending(x => x.Id).FirstOrDefaultAsync();

    private static string Clip(string? value, int max)
    {
        var text = value ?? "";
        return text.Length <= max ? text : text[..max] + "…";
    }
}
