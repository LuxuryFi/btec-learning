namespace DigitalAccessibilityResearch1.Models;

public static class QuestionDraftStatus
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
}

/// <summary>
/// An AI-generated quiz question waiting for Admin review. Drafts never reach learners:
/// an Admin must open, check and save each one through the normal question form.
/// </summary>
public class QuestionDraft
{
    public int Id { get; set; }
    public int LessonId { get; set; }
    public QuizQuestion Question { get; set; } = new();
    public string Status { get; set; } = QuestionDraftStatus.Pending;
    public string Model { get; set; } = "";
    public string PromptVersion { get; set; } = "";
    public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}
