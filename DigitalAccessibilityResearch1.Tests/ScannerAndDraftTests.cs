using System.Text.Json;
using DigitalAccessibilityResearch1.Data.Seeding;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Ai;

namespace DigitalAccessibilityResearch1.Tests;

public class AccessibilityScanTests
{
    private static readonly HashSet<string> Allowed = new() { "/", "/Learning" };

    private static AxeRuleResult Rule(string id, string impact = "serious", int nodes = 1, params string[] tags) => new()
    {
        Id = id, Impact = impact, Help = "Help " + id, Description = "Desc",
        HelpUrl = $"https://dequeuniversity.com/rules/axe/4.14/{id}",
        Tags = tags.ToList(),
        Nodes = Enumerable.Range(0, nodes).Select(i => new AxeNode { Target = new() { $"#el{i}" }, Html = "<img>", FailureSummary = "Fix it" }).ToList()
    };

    [Theory]
    [InlineData("wcag111", "1.1.1")]
    [InlineData("wcag1410", "1.4.10")]
    [InlineData("wcag412", "4.1.2")]
    [InlineData("wcag258", "2.5.8")]
    [InlineData("wcag2aa", null)]
    [InlineData("wcag21aa", null)]
    [InlineData("best-practice", null)]
    public void Wcag_criteria_are_read_from_axe_tags(string tag, string? expected) =>
        Assert.Equal(expected, AccessibilityScanService.WcagFromTag(tag));

    [Fact]
    public void Scan_keeps_only_known_pages_and_valid_rules_and_counts_correctly()
    {
        var submission = new ScanSubmission
        {
            AxeVersion = "4.14.1",
            Viewport = "1280x900",
            Pages =
            {
                new PageSubmission
                {
                    Url = "/", Title = "Home", Passes = 40,
                    Violations = { Rule("image-alt", "critical", 3, "wcag2a", "wcag111"), Rule("BAD RULE<script>"), Rule("region", "moderate", 1, "best-practice") },
                    Incomplete = { Rule("color-contrast", "serious", 2, "wcag2aa", "wcag143") }
                },
                new PageSubmission { Url = "https://evil.example/", Violations = { Rule("image-alt") } },
                new PageSubmission { Url = "/Learning", Error = "The page took too long to load." }
            }
        };

        var scan = AccessibilityScanService.BuildScan(submission, "admin", Allowed, DateTime.UtcNow);

        Assert.Equal(new[] { "/", "/Learning" }, scan.Pages.Select(p => p.Url));
        Assert.Equal(2, scan.ViolationCount);
        Assert.Equal(1, scan.CriticalOrSeriousCount);
        Assert.Equal(1, scan.NeedsReviewCount);
        var imageAlt = scan.Findings.Single(f => f.RuleId == "image-alt");
        Assert.Equal(new[] { "1.1.1" }, imageAlt.WcagCriteria);
        Assert.Equal(3, imageAlt.NodeCount);
        Assert.True(scan.Findings.Single(f => f.RuleId == "region").BestPractice);
        Assert.Equal("The page took too long to load.", scan.Pages[1].Error);
    }

    [Fact]
    public void Untrusted_help_links_and_impacts_are_dropped_and_nodes_capped()
    {
        var rule = Rule("link-name", "extreme", 25, "wcag244");
        rule.HelpUrl = "javascript:alert(1)";
        rule.NodeCount = 120;
        var scan = AccessibilityScanService.BuildScan(
            new ScanSubmission { Pages = { new PageSubmission { Url = "/", Violations = { rule } } } }, "a", Allowed, DateTime.UtcNow);

        var finding = scan.Findings.Single();
        Assert.Equal("", finding.HelpUrl);
        Assert.Equal("", finding.Impact);
        Assert.Equal(AccessibilityScanService.MaxNodesPerFinding, finding.Nodes.Count);
        Assert.Equal(120, finding.NodeCount);
    }

    [Fact]
    public void Comparison_only_uses_pages_scanned_both_times()
    {
        AccessibilityScan Scan(params (string Page, string Rule)[] items) => new()
        {
            Pages = items.Select(i => i.Page).Distinct().Select(p => new ScannedPage { Url = p }).ToList(),
            Findings = items.Select(i => new ScanFinding { PageUrl = i.Page, RuleId = i.Rule, Kind = ScanFindingKinds.Violation }).ToList()
        };
        var previous = Scan(("/", "image-alt"), ("/", "label"), ("/old", "link-name"));
        var current = Scan(("/", "label"), ("/", "color-contrast"), ("/new", "region"));

        var result = AccessibilityScanService.Compare(current, previous);

        Assert.Equal(new[] { ("/", "color-contrast") }, result.New);
        Assert.Equal(new[] { ("/", "image-alt") }, result.Resolved);
        Assert.Equal(1, result.Persisting);
    }

    [Fact]
    public void Findings_link_to_the_lessons_that_teach_the_fix()
    {
        var lessons = ContentSeeder.LoadSeedLessons().Select((l, i) => { l.Id = i + 1; return l; }).ToList();

        Assert.Equal("Text Alternatives for Images", AccessibilityScanService.LessonsFor("image-alt", new[] { "1.1.1" }, lessons)[0].Title);
        Assert.Equal("Readable Text and Colour Contrast", AccessibilityScanService.LessonsFor("color-contrast", new[] { "1.4.3" }, lessons)[0].Title);

        // A rule without an explicit mapping falls back to lessons that mention its WCAG criterion.
        var byCriterion = AccessibilityScanService.LessonsFor("some-future-rule", new[] { "2.4.7" }, lessons);
        Assert.NotEmpty(byCriterion);
        Assert.All(byCriterion, l => Assert.Contains("2.4.7", LessonSourceText.Build(l) + string.Join(" ", l.Questions.Select(q => q.Text + q.Explanation))));
    }
}

public class QuestionDraftParsingTests
{
    private const string Grounding = "Tab moves focus forward. Shift+Tab moves back. WCAG 2.4.7 Focus Visible requires a visible focus indicator.";

    private static object Q(string text, string[]? options = null, int correct = 0, string? explanation = "Because.", string[]? feedback = null) => new
    {
        text,
        options = options ?? new[] { "Tab", "Shift+Tab", "Escape", "Enter" },
        correctOption = correct,
        explanation,
        optionFeedback = feedback ?? new[] { "Right.", "Moves back.", "Closes dialogs.", "Activates." }
    };

    private static string Json(params object[] questions) => JsonSerializer.Serialize(new { questions });

    [Fact]
    public void Valid_questions_are_accepted()
    {
        Assert.True(QuestionDraftService.TryParse(Json(Q("Which key moves focus forward?")), Grounding, Array.Empty<string>(), 5,
            out var questions, out var dropped, out _));
        Assert.Single(questions!);
        Assert.Equal(0, dropped);
        Assert.Equal(4, questions![0].OptionExplanations.Count);
    }

    [Fact]
    public void Invalid_duplicate_and_ungrounded_questions_are_dropped()
    {
        var raw = Json(
            Q("Which key moves focus forward?"),                                            // ok
            Q("Which key moves focus FORWARD??"),                                           // duplicate in batch
            Q("Which key moves focus backward?", options: new[] { "Tab", "Shift+Tab", "Esc" }), // 3 options
            Q("Pick one", options: new[] { "Tab", "Enter", "Space", "All of the above" }),  // catch-all option
            Q("What does 1.4.11 require?"),                                                 // criterion not in lesson
            Q("Which key closes a dialog?", correct: 4),                                    // bad index
            Q("Which key activates?", feedback: new[] { "a", "b" }),                        // feedback count
            Q("What is a skip link?", options: new[] { "Tab", "tab", "Escape", "Enter" }),  // duplicate options
            Q("Existing question here"));                                                   // already in lesson

        Assert.True(QuestionDraftService.TryParse(raw, Grounding, new[] { "Existing question, here." }, 5, out var questions, out var dropped, out _));
        Assert.Equal(new[] { "Which key moves focus forward?" }, questions!.Select(q => q.Text));
        Assert.Equal(8, dropped);
    }

    [Fact]
    public void At_most_the_requested_number_is_kept()
    {
        var raw = Json(Q("Question one?"), Q("Question two?"), Q("Question three?"));
        Assert.True(QuestionDraftService.TryParse(raw, Grounding, Array.Empty<string>(), 2, out var questions, out var dropped, out _));
        Assert.Equal(2, questions!.Count);
        Assert.Equal(1, dropped);
    }

    [Fact]
    public void Fails_when_nothing_valid_remains()
    {
        Assert.False(QuestionDraftService.TryParse(Json(Q("x", correct: 9)), Grounding, Array.Empty<string>(), 5, out _, out _, out var error));
        Assert.Contains("None of the", error);
        Assert.False(QuestionDraftService.TryParse("not json", Grounding, Array.Empty<string>(), 5, out _, out _, out _));
    }

    [Fact]
    public void Shuffling_keeps_the_correct_answer_and_its_feedback_together()
    {
        var question = new QuizQuestion
        {
            Text = "q", Options = new() { "right", "w1", "w2", "w3" }, CorrectOption = 0, Explanation = "e",
            OptionExplanations = new() { "fb-right", "fb-w1", "fb-w2", "fb-w3" }
        };
        var positions = new HashSet<int>();
        var random = new Random(1);
        for (var i = 0; i < 50; i++)
        {
            var shuffled = QuestionDraftService.ShuffleOptions(question, random);
            Assert.Equal("right", shuffled.Options[shuffled.CorrectOption]);
            Assert.Equal("fb-right", shuffled.OptionExplanations[shuffled.CorrectOption]);
            for (var o = 0; o < 4; o++)
                Assert.Equal("fb-" + shuffled.Options[o], shuffled.OptionExplanations[o]);
            positions.Add(shuffled.CorrectOption);
        }
        Assert.Equal(4, positions.Count);
    }
}

public class NearDuplicateTests
{
    [Theory]
    [InlineData("which key moves focus forward", "which key usually moves focus forward", true)]
    [InlineData("which key moves focus forward", "which key moves focus backward", false)]
    [InlineData("what is alt text", "what is alt text", true)]
    [InlineData("tab key", "tab keys", false)]
    public void Light_rephrasings_count_as_duplicates(string a, string b, bool expected) =>
        Assert.Equal(expected, QuestionDraftService.IsNearDuplicate(a, b));
}
