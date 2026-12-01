namespace DigitalAccessibilityResearch1.Models;

/// <summary>
/// Where a learner stopped in a lesson (M7 Continue Learning). One document per user and lesson,
/// stored on the server so it works across devices. Separate from bookmarks, which are the
/// learner's own saved lessons and notes.
/// </summary>
public class LearningResume
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int LessonId { get; set; }

    /// <summary>Id of the last lesson part reached, e.g. "lesson-section-2" or "lesson-quiz". Empty = top.</summary>
    public string Anchor { get; set; } = "";
    public string AnchorLabel { get; set; } = "";
    public DateTime LastVisitedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A learner's lessons for one week. Saved once per week so the checklist stays stable.</summary>
public class WeeklyPlan
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";

    /// <summary>Monday of the week (Vietnam calendar date, stored as UTC-kind midnight).</summary>
    public DateTime WeekStart { get; set; }
    public List<int> LessonIds { get; set; } = new();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum PlanItemStatus { NotStarted, InProgress, Done }

public sealed class PlanItem
{
    public Lesson Lesson { get; init; } = new();
    public string Reason { get; init; } = "";
    public PlanItemStatus Status { get; init; }
    public int? LatestScore { get; init; }

    /// <summary>Materials to study for this goal (required ones first), shown while the goal is open.</summary>
    public IReadOnlyList<LearningResource> Resources { get; set; } = Array.Empty<LearningResource>();
}

public sealed class WeakQuestion
{
    public int LessonId { get; init; }
    public string LessonTitle { get; init; } = "";
    public string Question { get; init; } = "";
    public int Answered { get; init; }
    public int Accuracy { get; init; }
}

public sealed class ContinueLearningItem
{
    public Lesson Lesson { get; init; } = new();
    public string Anchor { get; init; } = "";
    public string AnchorLabel { get; init; } = "";
    public DateTime LastVisitedUtc { get; init; }
}

public sealed class LearningPathViewModel
{
    public DateTime WeekStart { get; init; }
    public IReadOnlyList<PlanItem> WeeklyGoals { get; init; } = Array.Empty<PlanItem>();
    public int WeeklyDone => WeeklyGoals.Count(g => g.Status == PlanItemStatus.Done);
    public IReadOnlyList<WeakQuestion> WeakQuestions { get; init; } = Array.Empty<WeakQuestion>();
    public ContinueLearningItem? Continue { get; init; }
    public int PassedLessons { get; init; }
    public int TotalLessons { get; init; }
    public IReadOnlyList<Lesson> Recommendations { get; init; } = Array.Empty<Lesson>();
    public IReadOnlyDictionary<int, int?> RecommendationScores { get; init; } = new Dictionary<int, int?>();
}
