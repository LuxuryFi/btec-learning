namespace DigitalAccessibilityResearch1.Models;

/// <summary>
/// One automated accessibility scan (axe-core) of selected pages of this application.
/// Stored as a single MongoDB document; findings are embedded and capped in size.
/// </summary>
public class AccessibilityScan
{
    public int Id { get; set; }
    public string StartedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string AxeVersion { get; set; } = "";
    public string Viewport { get; set; } = "";
    public List<ScannedPage> Pages { get; set; } = new();
    public List<ScanFinding> Findings { get; set; } = new();

    // Summary counts are stored so the history list does not need to load findings.
    public int PageCount { get; set; }
    public int ViolationCount { get; set; }
    public int NeedsReviewCount { get; set; }
    public int CriticalOrSeriousCount { get; set; }
}

public class ScannedPage
{
    public string Url { get; set; } = "";
    public string Title { get; set; } = "";
    public int Violations { get; set; }
    public int NeedsReview { get; set; }
    public int PassedRules { get; set; }
    public string? Error { get; set; }
}

public static class ScanFindingKinds
{
    /// <summary>axe found a failure.</summary>
    public const string Violation = "violation";

    /// <summary>axe could not decide; a person must check ("incomplete" in axe).</summary>
    public const string NeedsReview = "needs-review";
}

public class ScanFinding
{
    public string PageUrl { get; set; } = "";
    public string RuleId { get; set; } = "";
    public string Kind { get; set; } = ScanFindingKinds.Violation;
    public string Impact { get; set; } = "";
    public string Help { get; set; } = "";
    public string Description { get; set; } = "";
    public string HelpUrl { get; set; } = "";

    /// <summary>WCAG success criteria, e.g. "1.1.1". Empty for best-practice rules.</summary>
    public List<string> WcagCriteria { get; set; } = new();
    public bool BestPractice { get; set; }

    /// <summary>Total affected elements; only the first few are kept in <see cref="Nodes"/>.</summary>
    public int NodeCount { get; set; }
    public List<ScanNode> Nodes { get; set; } = new();
}

public class ScanNode
{
    public string Target { get; set; } = "";
    public string Html { get; set; } = "";
    public string FailureSummary { get; set; } = "";
}
