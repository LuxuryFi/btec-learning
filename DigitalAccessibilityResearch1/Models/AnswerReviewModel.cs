namespace DigitalAccessibilityResearch1.Models;

/// <summary>Shared by the post-quiz results and the attempt review page.</summary>
public sealed class AnswerReviewModel
{
    public Lesson Lesson { get; init; } = new();

    public IReadOnlyList<int> Answers { get; init; } = Array.Empty<int>();

    /// <summary>Set when the answers come from a saved attempt; required for AI explanations.</summary>
    public int? AttemptId { get; init; }
}

public sealed class AttemptReviewViewModel
{
    public TaskAttempt Attempt { get; init; } = new();

    public AnswerReviewModel Review { get; init; } = new();

    public bool Passed { get; init; }
}
